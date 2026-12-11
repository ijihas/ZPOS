// Phase 4 inventory through the API: items, suppliers, purchase invoices (draft → post, duplicate warning, free goods,
// idempotent and concurrent posting), weighted average, sale cost, transfers at cost, negative stock, purchase orders,
// returns, opening stock, reports and permissions.
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.Modules.InventoryAccounts.Inventory.Application;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class InventoryTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    private async Task<Guid> ItemAsync(OwnerSession o, string name, object? extra = null)
    {
        var body = new Dictionary<string, object?> { ["name"] = name, ["sellingPrice"] = 150, ["purchasePrice"] = 100, ["taxRate"] = 18 };
        if (extra is not null) foreach (var p in extra.GetType().GetProperties()) body[p.Name.Length > 0 ? char.ToLowerInvariant(p.Name[0]) + p.Name[1..] : p.Name] = p.GetValue(extra);
        return (await _api.PostJsonAsync("/api/inventory/items", body, o.Token)).GetProperty("id").GetGuid();
    }

    private async Task<Guid> SupplierAsync(OwnerSession o, string name = "Fresh Farms") =>
        (await _api.PostJsonAsync("/api/inventory/suppliers", new { name, paymentTermsDays = 30 }, o.Token)).GetProperty("id").GetGuid();

    private async Task<JsonElement> PostedInvoiceAsync(OwnerSession o, Guid supplier, string number, params object[] lines)
    {
        var draft = await _api.PostJsonAsync("/api/inventory/purchase-invoices",
            new { supplierId = supplier, supplierInvoiceNumber = number, supplierInvoiceDate = "2026-12-01", lines }, o.Token);
        return await _api.PostJsonAsync($"/api/inventory/purchase-invoices/{draft.GetProperty("id").GetGuid()}/post", new { }, o.Token);
    }

    private async Task<JsonElement> StockAsync(OwnerSession o, Guid item) =>
        (await _api.GetJsonAsync($"/api/inventory/items/{item}", o.Token)).GetProperty("stock");

    [Fact]
    public async Task Items_get_codes_barcodes_are_unique_and_units_need_a_factor()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var created = await _api.PostJsonAsync("/api/inventory/items", new
        {
            name = "Fresh Milk 1 L", nameAr = "حليب طازج", sellingPrice = 0.65, purchasePrice = 0.45, taxRate = 5, hsnSac = "0401", reorderLevel = 10,
            barcodes = new[] { new { barcode = "6291000001012", unit = (string?)null }, new { barcode = "6291000001999", unit = (string?)"CTN" } },
            units = new[] { new { unit = "CTN", factor = 12, sellingPrice = (decimal?)7.2 } },
        }, owner.Token);
        Assert.Matches(@"^PRD-\d{6}$", created.GetProperty("code").GetString()!);
        Assert.Equal(2, created.GetProperty("barcodes").GetArrayLength());

        await AssertProblemAsync(await _api.PostAsync("/api/inventory/items", new { name = "Other", barcodes = new[] { new { barcode = "6291000001012" } } }, owner.Token),
            HttpStatusCode.Conflict, "item.barcode_taken");
        var badUnit = await _api.PostAsync("/api/inventory/items", new { name = "Bad", units = new[] { new { unit = "CTN", factor = 0 } } }, owner.Token);
        await AssertProblemAsync(badUnit, HttpStatusCode.BadRequest, "validation.failed");
        var badRate = await _api.PostAsync("/api/inventory/items", new { name = "Bad rate", taxRate = 7 }, owner.Token);
        await AssertProblemAsync(badRate, HttpStatusCode.BadRequest, "validation.failed");

        // Scanning the carton barcode finds the item in cartons.
        var scan = await _api.GetJsonAsync("/api/inventory/items/lookup?barcode=6291000001999", owner.Token);
        Assert.Equal("CTN", scan.GetProperty("matchedUnit").GetString());
        Assert.Equal("Fresh Milk 1 L", scan.GetProperty("name").GetString());
        var search = await _api.GetJsonAsync("/api/inventory/items/search?q=milk", owner.Token);
        Assert.Single(search.EnumerateArray());
    }

    [Fact]
    public async Task Posting_purchases_builds_the_weighted_average_and_the_supplier_balance()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var rice = await ItemAsync(owner, "Basmati Rice 5 kg");
        var supplier = await SupplierAsync(owner);

        // 10 @ 100 excl. 18 % GST: taxable 1000, tax 180, total 1180; cost 100 (tax is recoverable).
        var first = await PostedInvoiceAsync(owner, supplier, "GF-1", new { itemId = rice, quantity = 10, rate = 100 });
        Assert.Equal("Posted", first.GetProperty("status").GetString());
        Assert.Equal(1180m, first.GetProperty("grandTotal").GetDecimal());
        Assert.Equal(100m, first.GetProperty("lines")[0].GetProperty("unitCost").GetDecimal());
        Assert.Matches(@"^PI-BR1-\d{4}-000001$", first.GetProperty("number").GetString()!);

        // 20 @ 130 → average (1000 + 2600) / 30 = 120.
        await PostedInvoiceAsync(owner, supplier, "GF-2", new { itemId = rice, quantity = 20, rate = 130 });
        var stock = (await StockAsync(owner, rice))[0];
        Assert.Equal(30m, stock.GetProperty("quantity").GetDecimal());
        Assert.Equal(120m, stock.GetProperty("averageCost").GetDecimal());
        Assert.Equal(3600m, stock.GetProperty("value").GetDecimal());

        var s = await _api.GetJsonAsync($"/api/inventory/suppliers/{supplier}", owner.Token);
        Assert.Equal(1180m + 3068m, s.GetProperty("balance").GetDecimal());

        // The item's purchase price follows the last purchase.
        Assert.Equal(130m, (await _api.GetJsonAsync($"/api/inventory/items/{rice}", owner.Token)).GetProperty("purchasePrice").GetDecimal());
    }

    [Fact]
    public async Task Free_goods_and_alternate_units_go_into_stock_in_base_units()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var water = await ItemAsync(owner, "Water 500 ml", new { units = new[] { new { unit = "CTN", factor = 24 } } });
        var supplier = await SupplierAsync(owner);

        // 2 cartons @ 240 + 1 free carton: 72 bottles for 480 → 6.6667 each.
        var posted = await PostedInvoiceAsync(owner, supplier, "W-1", new { itemId = water, unit = "CTN", quantity = 2, freeQuantity = 1, rate = 240, taxRate = 0 });
        Assert.Equal(6.6667m, posted.GetProperty("lines")[0].GetProperty("unitCost").GetDecimal());
        Assert.Equal(1m, posted.GetProperty("totalFreeQuantity").GetDecimal());
        var stock = (await StockAsync(owner, water))[0];
        Assert.Equal(72m, stock.GetProperty("quantity").GetDecimal());
    }

    [Fact]
    public async Task A_duplicate_supplier_invoice_number_needs_confirmation()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Sugar 1 kg");
        var supplier = await SupplierAsync(owner);
        await PostedInvoiceAsync(owner, supplier, "GF-8854", new { itemId = item, quantity = 1, rate = 50 });

        var draft = await _api.PostJsonAsync("/api/inventory/purchase-invoices", new
        {
            supplierId = supplier, supplierInvoiceNumber = "gf-8854", supplierInvoiceDate = "2026-12-02", lines = new[] { new { itemId = item, quantity = 1, rate = 50 } },
        }, owner.Token);
        Assert.NotEqual(JsonValueKind.Null, draft.GetProperty("duplicateOf").ValueKind);

        var id = draft.GetProperty("id").GetGuid();
        var refused = await AssertProblemAsync(await _api.PostAsync($"/api/inventory/purchase-invoices/{id}/post", new { }, owner.Token),
            HttpStatusCode.Conflict, "purchase.duplicate_invoice");
        Assert.Equal("Posted", refused.GetProperty("args").GetProperty("invoiceStatus").GetString());

        var posted = await _api.PostJsonAsync($"/api/inventory/purchase-invoices/{id}/post", new { confirmDuplicate = true }, owner.Token);
        Assert.Equal("Posted", posted.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Posting_is_idempotent_even_when_two_requests_race()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Eggs 12 pcs");
        var supplier = await SupplierAsync(owner);
        var draft = await _api.PostJsonAsync("/api/inventory/purchase-invoices", new
        {
            supplierId = supplier, supplierInvoiceNumber = "E-1", supplierInvoiceDate = "2026-12-01", lines = new[] { new { itemId = item, quantity = 5, rate = 10 } },
        }, owner.Token);
        var id = draft.GetProperty("id").GetGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => _api.PostAsync($"/api/inventory/purchase-invoices/{id}/post", new { }, owner.Token)));
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(responses, r => Assert.True(r.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict, r.StatusCode.ToString()));
        Assert.Equal(HttpStatusCode.OK, (await _api.PostAsync($"/api/inventory/purchase-invoices/{id}/post", new { }, owner.Token)).StatusCode);

        Assert.Equal(5m, (await StockAsync(owner, item))[0].GetProperty("quantity").GetDecimal());
        var movements = await _api.GetJsonAsync($"/api/inventory/reports/movement?itemId={item}", owner.Token);
        Assert.Single(movements.EnumerateArray());
        Assert.Equal(59m, (await _api.GetJsonAsync($"/api/inventory/suppliers/{supplier}", owner.Token)).GetProperty("balance").GetDecimal());

        // Posted invoices are read-only.
        await AssertProblemAsync(await _api.PutAsync($"/api/inventory/purchase-invoices/{id}", new
        {
            supplierId = supplier, supplierInvoiceNumber = "E-1", supplierInvoiceDate = "2026-12-01", lines = new[] { new { itemId = item, quantity = 9, rate = 10 } },
        }, owner.Token), HttpStatusCode.Conflict, "purchase.read_only");
    }

    [Fact]
    public async Task A_sale_takes_the_current_average_cost()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Detergent");
        var supplier = await SupplierAsync(owner);
        await PostedInvoiceAsync(owner, supplier, "D-1", new { itemId = item, quantity = 10, rate = 100, taxRate = 0 });
        await PostedInvoiceAsync(owner, supplier, "D-2", new { itemId = item, quantity = 10, rate = 120, taxRate = 0 });

        // Sales arrive with the POS modules; they post through the same ledger.
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var tenant = scope.ServiceProvider.GetRequiredService<TenantContext>();
        tenant.SetUser(owner.UserId);
        tenant.SetCompany(owner.CompanyId, owner.HeadOfficeId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        var result = (await scope.ServiceProvider.GetRequiredService<StockLedger>().ApplyAsync(
            [new StockMove(owner.HeadOfficeId, item, StockTransactionType.Sale, -3, null, "test_sale", Guid.NewGuid(), "S-1", DateTime.UtcNow)], default))[0];
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        Assert.Equal(110m, result.UnitCost);
        Assert.Equal(-330m, result.Value);
        var stock = (await StockAsync(owner, item))[0];
        Assert.Equal((17m, 110m, 1870m), (stock.GetProperty("quantity").GetDecimal(), stock.GetProperty("averageCost").GetDecimal(), stock.GetProperty("value").GetDecimal()));
    }

    [Fact]
    public async Task Transfers_move_stock_at_cost_and_keep_the_total_value()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var branch2 = (await _api.PostJsonAsync("/api/branches", new { name = "Second shop" }, owner.Token)).GetProperty("id").GetGuid();
        var item = await ItemAsync(owner, "Soap");
        var supplier = await SupplierAsync(owner);
        await PostedInvoiceAsync(owner, supplier, "S-1", new { itemId = item, quantity = 10, rate = 30, taxRate = 0 });
        await PostedInvoiceAsync(owner, supplier, "S-2", new { itemId = item, quantity = 10, rate = 50, taxRate = 0 }); // avg 40, value 800

        var draft = await _api.PostJsonAsync("/api/inventory/transfers",
            new { fromBranchId = owner.HeadOfficeId, toBranchId = branch2, lines = new[] { new { itemId = item, quantity = 5 } } }, owner.Token);
        Assert.Matches(@"^TR-BR1-", draft.GetProperty("number").GetString()!);
        var posted = await _api.PostJsonAsync($"/api/inventory/transfers/{draft.GetProperty("id").GetGuid()}/post", new { }, owner.Token);
        Assert.Equal(200m, posted.GetProperty("totalValue").GetDecimal());

        var stock = (await StockAsync(owner, item)).EnumerateArray().ToDictionary(s => s.GetProperty("branchId").GetGuid());
        Assert.Equal((15m, 40m), (stock[owner.HeadOfficeId].GetProperty("quantity").GetDecimal(), stock[owner.HeadOfficeId].GetProperty("averageCost").GetDecimal()));
        Assert.Equal((5m, 40m), (stock[branch2].GetProperty("quantity").GetDecimal(), stock[branch2].GetProperty("averageCost").GetDecimal()));
        Assert.Equal(800m, stock.Values.Sum(s => s.GetProperty("value").GetDecimal()));

        await AssertProblemAsync(await _api.PostAsync("/api/inventory/transfers",
            new { fromBranchId = branch2, toBranchId = branch2, lines = new[] { new { itemId = item, quantity = 1 } } }, owner.Token), HttpStatusCode.BadRequest, "validation.failed");
    }

    [Fact]
    public async Task Negative_stock_is_allowed_with_a_warning()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Bread", new { reorderLevel = 5 });
        var opening = await _api.PostJsonAsync("/api/inventory/opening-stock",
            new { lines = new[] { new { itemId = item, quantity = 2, unitCost = 3 } } }, owner.Token);
        Assert.Equal(6m, opening.GetProperty("value").GetDecimal());

        var draft = await _api.PostJsonAsync("/api/inventory/adjustments",
            new { reason = "Damage", lines = new[] { new { itemId = item, quantityChange = -5 } } }, owner.Token);
        var posted = await _api.PostJsonAsync($"/api/inventory/adjustments/{draft.GetProperty("id").GetGuid()}/post", new { }, owner.Token);
        Assert.Equal(item, Assert.Single(posted.GetProperty("negativeStockItems").EnumerateArray()).GetGuid());
        Assert.Equal(-15m, posted.GetProperty("totalValue").GetDecimal());
        Assert.Equal(-3m, (await StockAsync(owner, item))[0].GetProperty("quantity").GetDecimal());

        var movement = (await _api.GetJsonAsync($"/api/inventory/reports/movement?itemId={item}", owner.Token)).EnumerateArray().ToList();
        Assert.True(movement[^1].GetProperty("wentNegative").GetBoolean());
        var low = await _api.GetJsonAsync("/api/inventory/reports/low-stock", owner.Token);
        Assert.Contains(low.EnumerateArray(), r => r.GetProperty("itemId").GetGuid() == item);
        var list = await _api.GetJsonAsync("/api/inventory/items?stock=Out", owner.Token);
        Assert.Equal(1, list.GetProperty("summary").GetProperty("outOfStock").GetInt32());
    }

    [Fact]
    public async Task Invoices_import_open_order_quantities_and_close_the_order()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Oil 1 L");
        var supplier = await SupplierAsync(owner);
        var order = await _api.PostJsonAsync("/api/inventory/purchase-orders",
            new { supplierId = supplier, lines = new[] { new { itemId = item, quantity = 10, rate = 90 } } }, owner.Token);
        var orderId = order.GetProperty("id").GetGuid();
        await AssertProblemAsync(await _api.GetAsync($"/api/inventory/purchase-orders/{orderId}/open-lines", owner.Token), HttpStatusCode.Conflict, "purchase_order.not_open");
        await _api.PostJsonAsync($"/api/inventory/purchase-orders/{orderId}/status", new { status = "Open" }, owner.Token);

        var open = await _api.GetJsonAsync($"/api/inventory/purchase-orders/{orderId}/open-lines", owner.Token);
        var line = Assert.Single(open.EnumerateArray());
        Assert.Equal(10m, line.GetProperty("quantity").GetDecimal());

        // Receive 6, then the remaining 4: the order closes.
        await PostedInvoiceAsync(owner, supplier, "OIL-1", new { itemId = item, quantity = 6, rate = 90, purchaseOrderLineId = line.GetProperty("purchaseOrderLineId").GetGuid() });
        Assert.Equal(4m, (await _api.GetJsonAsync($"/api/inventory/purchase-orders/{orderId}/open-lines", owner.Token))[0].GetProperty("quantity").GetDecimal());
        await PostedInvoiceAsync(owner, supplier, "OIL-2", new { itemId = item, quantity = 4, rate = 90, purchaseOrderLineId = line.GetProperty("purchaseOrderLineId").GetGuid() });
        Assert.Equal("Closed", (await _api.GetJsonAsync($"/api/inventory/purchase-orders/{orderId}", owner.Token)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Returns_leave_at_average_cost_reduce_the_supplier_balance_and_cannot_exceed_the_invoice()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "Juice");
        var supplier = await SupplierAsync(owner);
        var invoice = await PostedInvoiceAsync(owner, supplier, "J-1", new { itemId = item, quantity = 10, rate = 20, taxRate = 0 });
        var invoiceId = invoice.GetProperty("id").GetGuid();

        var tooMany = await _api.PostJsonAsync("/api/inventory/purchase-returns",
            new { supplierId = supplier, purchaseInvoiceId = invoiceId, lines = new[] { new { itemId = item, quantity = 11, rate = 20, taxRate = 0 } } }, owner.Token);
        await AssertProblemAsync(await _api.PostAsync($"/api/inventory/purchase-returns/{tooMany.GetProperty("id").GetGuid()}/post", new { }, owner.Token),
            HttpStatusCode.BadRequest, "validation.failed");

        var ret = await _api.PostJsonAsync("/api/inventory/purchase-returns",
            new { supplierId = supplier, purchaseInvoiceId = invoiceId, reason = "Expired", lines = new[] { new { itemId = item, quantity = 3, rate = 20, taxRate = 0 } } }, owner.Token);
        var posted = await _api.PostJsonAsync($"/api/inventory/purchase-returns/{ret.GetProperty("id").GetGuid()}/post", new { }, owner.Token);
        Assert.Equal(20m, posted.GetProperty("lines")[0].GetProperty("unitCost").GetDecimal());
        Assert.Equal(7m, (await StockAsync(owner, item))[0].GetProperty("quantity").GetDecimal());
        Assert.Equal(140m, (await _api.GetJsonAsync($"/api/inventory/suppliers/{supplier}", owner.Token)).GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Reports_and_csv_export()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await ItemAsync(owner, "=SUM(A1) Tea");
        var supplier = await SupplierAsync(owner);
        await PostedInvoiceAsync(owner, supplier, "T-1", new { itemId = item, quantity = 4, rate = 25 });

        var onHand = await _api.GetJsonAsync("/api/inventory/reports/stock-on-hand", owner.Token);
        Assert.Equal(100m, Assert.Single(onHand.EnumerateArray()).GetProperty("value").GetDecimal());
        var valuation = await _api.GetJsonAsync("/api/inventory/reports/valuation", owner.Token);
        Assert.Equal(100m, valuation[0].GetProperty("value").GetDecimal());
        var register = await _api.GetJsonAsync("/api/inventory/reports/purchase-register", owner.Token);
        Assert.Equal(118m, Assert.Single(register.EnumerateArray()).GetProperty("grandTotal").GetDecimal());

        // Date filters (as the report page sends them: plain dates).
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var dated = await _api.GetJsonAsync($"/api/inventory/reports/purchase-register?from=2000-01-01&to={today}", owner.Token);
        Assert.Single(dated.EnumerateArray());
        var movement = await _api.GetJsonAsync($"/api/inventory/reports/movement?from=2000-01-01&to={today}", owner.Token);
        Assert.Single(movement.EnumerateArray());
        Assert.Empty((await _api.GetJsonAsync("/api/inventory/reports/movement?from=2000-01-01&to=2000-01-02", owner.Token)).EnumerateArray());
        Assert.Equal(1, (await _api.GetJsonAsync($"/api/inventory/purchase-invoices?from=2000-01-01&to={today}", owner.Token)).GetProperty("total").GetInt32());

        var csv = await _api.GetAsync("/api/inventory/reports/stock-on-hand?format=csv", owner.Token);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        var text = await csv.Content.ReadAsStringAsync();
        Assert.StartsWith("Code,Item,Category", text.TrimStart('﻿'));
        Assert.Contains("'=SUM(A1) Tea", text); // formula injection neutralised
    }

    [Fact]
    public async Task Permissions_separate_viewing_drafting_and_posting()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var cashier = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Cashier"));
        var item = await ItemAsync(owner, "Candles");

        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/inventory/items", cashier)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.PostAsync("/api/inventory/items", new { name = "X" }, cashier)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/inventory/purchase-invoices", cashier)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/inventory/reports/stock-on-hand", cashier)).StatusCode);

        // Another company sees none of it.
        var other = await _api.OnboardOwnerAsync(withLaundry: false);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.GetAsync($"/api/inventory/items/{item}", other.Token)).StatusCode);
    }
}
