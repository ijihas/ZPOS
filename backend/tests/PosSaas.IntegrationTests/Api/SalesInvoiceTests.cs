// Phase 4B sales invoices through the API: stock leaves at average cost (cost of goods sold stored), payments and
// customer credit (limit, walk-in pays in full, no overpayment, Credit is not a payment), the role discount limit,
// IGST for another state, idempotent posting and the sales register.
using System.Net;
using System.Text.Json;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class SalesInvoiceTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    /// <summary>An item (exclusive prices: 18 % GST on top) with 10 in stock at an average cost of 60.</summary>
    private async Task<Guid> StockedItemAsync(OwnerSession o, decimal price = 100)
    {
        var id = (await _api.PostJsonAsync("/api/inventory/items",
            new { name = UniqueName("Sale item"), sellingPrice = price, purchasePrice = 60, taxRate = 18, openingStock = new { quantity = 10, unitCost = 60 } },
            o.Token)).GetProperty("id").GetGuid();
        await _api.PutJsonAsync("/api/settings/tax", new { taxMode = "IndiaGST", pricesIncludeTax = false, defaultTaxRate = 18 }, o.Token);
        return id;
    }

    private async Task<Guid> MethodAsync(OwnerSession o, string kind) =>
        (await _api.GetJsonAsync("/api/settings/payment-methods", o.Token)).EnumerateArray()
            .First(m => m.GetProperty("kind").GetString() == kind).GetProperty("id").GetGuid();

    private async Task<JsonElement> DraftAsync(string token, object body) => await _api.PostJsonAsync("/api/inventory/sales-invoices", body, token);

    private Task<HttpResponseMessage> PostAsync(string token, Guid id, object payments) =>
        _api.PostAsync($"/api/inventory/sales-invoices/{id}/post", new { payments }, token);

    [Fact]
    public async Task A_cash_sale_takes_stock_out_at_average_cost_and_records_the_cost_of_goods_sold()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await StockedItemAsync(owner);
        var cash = await MethodAsync(owner, "Cash");

        var draft = await DraftAsync(owner.Token, new { lines = new[] { new { itemId = item, quantity = 3 } } });
        Assert.Matches(@"^INV-BR1-\d{4}-000001$", draft.GetProperty("number").GetString()!);
        Assert.Equal("Walk-in customer", draft.GetProperty("customerName").GetString());
        Assert.Equal(100m, draft.GetProperty("lines")[0].GetProperty("rate").GetDecimal()); // the item's selling price
        Assert.Equal(354m, draft.GetProperty("grandTotal").GetDecimal()); // 300 + 18 % GST

        var posted = await ReadAsync(await PostAsync(owner.Token, draft.GetProperty("id").GetGuid(), new[] { new { paymentMethodId = cash, amount = 354 } }));
        Assert.Equal("Posted", posted.GetProperty("status").GetString());
        Assert.Equal(180m, posted.GetProperty("costTotal").GetDecimal()); // 3 × average 60
        Assert.Equal(60m, posted.GetProperty("lines")[0].GetProperty("unitCost").GetDecimal());
        Assert.Equal(0m, posted.GetProperty("balanceDue").GetDecimal());
        Assert.Equal(27m, posted.GetProperty("taxSummary")[0].GetProperty("cgst").GetDecimal());

        var stock = (await _api.GetJsonAsync($"/api/inventory/items/{item}", owner.Token)).GetProperty("stock")[0];
        Assert.Equal(7m, stock.GetProperty("quantity").GetDecimal());
        Assert.Equal(60m, stock.GetProperty("averageCost").GetDecimal());

        var register = await _api.GetJsonAsync("/api/inventory/reports/sales-register", owner.Token);
        Assert.Equal(354m, Assert.Single(register.EnumerateArray()).GetProperty("grandTotal").GetDecimal());
    }

    [Fact]
    public async Task The_unpaid_rest_goes_on_the_customer_account_within_the_credit_limit()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await StockedItemAsync(owner);
        var cash = await MethodAsync(owner, "Cash");
        var customer = (await _api.PostJsonAsync("/api/customers", new { name = "Khata Buyer", phone = "9000077777" }, owner.Token)).GetProperty("id").GetGuid();
        await _api.PutJsonAsync($"/api/customers/{customer}/credit-limit", new { creditLimit = 100 }, owner.Token);

        var draft = await DraftAsync(owner.Token, new { customerId = customer, lines = new[] { new { itemId = item, quantity = 1 } } }); // 118
        var id = draft.GetProperty("id").GetGuid();
        Assert.Equal("Khata Buyer", draft.GetProperty("customerName").GetString());

        // All 118 on account is over the 100 limit; paying 50 leaves 68, which fits.
        await AssertProblemAsync(await PostAsync(owner.Token, id, Array.Empty<object>()), HttpStatusCode.Conflict, "customer.credit_limit_exceeded");
        var posted = await ReadAsync(await PostAsync(owner.Token, id, new[] { new { paymentMethodId = cash, amount = 50 } }));
        Assert.Equal((50m, 68m), (posted.GetProperty("amountPaid").GetDecimal(), posted.GetProperty("balanceDue").GetDecimal()));

        var c = await _api.GetJsonAsync($"/api/customers/{customer}", owner.Token);
        Assert.Equal(68m, c.GetProperty("balance").GetDecimal());
        Assert.Equal(32m, c.GetProperty("availableCredit").GetDecimal());
    }

    [Fact]
    public async Task Walk_in_buyers_pay_in_full_payments_cannot_exceed_the_total_and_credit_is_not_a_payment()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await StockedItemAsync(owner);
        var cash = await MethodAsync(owner, "Cash");
        var card = await MethodAsync(owner, "Card");
        var credit = await MethodAsync(owner, "Credit");
        var id = (await DraftAsync(owner.Token, new { customerName = "Counter sale", lines = new[] { new { itemId = item, quantity = 1 } } })).GetProperty("id").GetGuid();

        await AssertProblemAsync(await PostAsync(owner.Token, id, new[] { new { paymentMethodId = cash, amount = 100 } }), HttpStatusCode.Conflict, "sales.walk_in_must_pay");
        await AssertProblemAsync(await PostAsync(owner.Token, id, new[] { new { paymentMethodId = cash, amount = 200 } }), HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await PostAsync(owner.Token, id, new[] { new { paymentMethodId = credit, amount = 118 } }), HttpStatusCode.BadRequest, "validation.failed");

        // Split between cash and card.
        var posted = await ReadAsync(await _api.PostAsync($"/api/inventory/sales-invoices/{id}/post", new
        {
            payments = new object[] { new { paymentMethodId = cash, amount = 18 }, new { paymentMethodId = card, amount = 100, reference = "AUTH-1234" } },
        }, owner.Token));
        Assert.Equal(2, posted.GetProperty("payments").GetArrayLength());
        Assert.Equal("AUTH-1234", posted.GetProperty("payments")[1].GetProperty("reference").GetString());
        Assert.Equal("Counter sale", posted.GetProperty("customerName").GetString());
    }

    [Fact]
    public async Task Discounts_above_the_role_limit_are_refused()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await StockedItemAsync(owner);
        var cashier = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Cashier")); // limit 10 %

        var tooMuch = await _api.PostAsync("/api/inventory/sales-invoices",
            new { lines = new[] { new { itemId = item, quantity = 1, discount = new { kind = "Percent", value = 15 } } } }, cashier);
        var problem = await AssertProblemAsync(tooMuch, HttpStatusCode.BadRequest, "validation.failed");
        Assert.True(problem.GetProperty("errors").TryGetProperty("lines[0].discount", out _));

        var billTooMuch = await _api.PostAsync("/api/inventory/sales-invoices",
            new { billDiscount = new { kind = "Amount", value = 20 }, lines = new[] { new { itemId = item, quantity = 1 } } }, cashier); // 20 %
        Assert.True((await AssertProblemAsync(billTooMuch, HttpStatusCode.BadRequest, "validation.failed")).GetProperty("errors").TryGetProperty("billDiscount", out _));

        var ok = await _api.PostAsync("/api/inventory/sales-invoices",
            new { lines = new[] { new { itemId = item, quantity = 1, discount = new { kind = "Percent", value = 10 } } } }, cashier);
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);

        // The owner may give any discount.
        var owners = await _api.PostAsync("/api/inventory/sales-invoices",
            new { lines = new[] { new { itemId = item, quantity = 1, discount = new { kind = "Percent", value = 50 } } } }, owner.Token);
        Assert.Equal(HttpStatusCode.Created, owners.StatusCode);
    }

    [Fact]
    public async Task A_customer_in_another_state_is_charged_igst()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        await _api.PutJsonAsync("/api/settings/profile", new { name = "Karnataka Co", taxRegistrationNo = "29ABCDE1234F1Z5" }, owner.Token);
        var item = await StockedItemAsync(owner);
        var customer = (await _api.PostJsonAsync("/api/customers",
            new { name = "Mumbai Traders", phone = "9000088888", taxNumber = "27ABCDE1234F1Z5" }, owner.Token)).GetProperty("id").GetGuid();

        var draft = await DraftAsync(owner.Token, new { customerId = customer, lines = new[] { new { itemId = item, quantity = 1 } } });
        Assert.True(draft.GetProperty("interState").GetBoolean());
        Assert.Equal("27", draft.GetProperty("customerStateCode").GetString());
        Assert.Equal(18m, draft.GetProperty("taxSummary")[0].GetProperty("igst").GetDecimal());
    }

    [Fact]
    public async Task Posting_twice_moves_stock_once()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var item = await StockedItemAsync(owner);
        var cash = await MethodAsync(owner, "Cash");
        var id = (await DraftAsync(owner.Token, new { lines = new[] { new { itemId = item, quantity = 2 } } })).GetProperty("id").GetGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => PostAsync(owner.Token, id, new[] { new { paymentMethodId = cash, amount = 236 } })));
        Assert.Contains(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(owner.Token, id, new[] { new { paymentMethodId = cash, amount = 236 } })).StatusCode);
        Assert.Equal(8m, (await _api.GetJsonAsync($"/api/inventory/items/{item}", owner.Token)).GetProperty("stock")[0].GetProperty("quantity").GetDecimal());

        await AssertProblemAsync(await _api.PutAsync($"/api/inventory/sales-invoices/{id}", new { lines = new[] { new { itemId = item, quantity = 1 } } }, owner.Token),
            HttpStatusCode.Conflict, "sales.read_only");
    }

    [Fact]
    public async Task Staff_without_sales_permission_cannot_sell()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var staff = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Staff"));
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/inventory/sales-invoices", staff)).StatusCode);
    }
}
