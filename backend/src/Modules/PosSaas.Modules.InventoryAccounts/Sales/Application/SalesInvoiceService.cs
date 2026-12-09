// Sales invoices (Phase 4B). Drafts are saved freely and priced by the tax engine (the customer's GST state decides
// CGST+SGST or IGST). Every save and post checks the discounts against the user's role limit (spec 5.6). Posting:
// payments by method (no more than the total; Credit is not a payment), the rest on the customer's account within
// the credit limit (a walk-in buyer pays in full), stock out at average cost, SalesInvoicePosted to the outbox.
// Posting is idempotent (claimed status).
using Microsoft.EntityFrameworkCore;
using PosSaas.Customers.Application;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Application;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.Modules.InventoryAccounts.Sales.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Events;
using PosSaas.SharedKernel.Numbering;
using PosSaas.SharedKernel.Pricing;
using PosSaas.Tax;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Sales.Application;

/// <param name="Rate">Null = the item's selling price (the unit's own price for an alternate unit, else base price × factor).</param>
public sealed record SalesLineRequest(Guid ItemId, decimal Quantity, decimal? Rate = null, string? Unit = null, Discount? Discount = null, decimal? TaxRate = null);

/// <param name="CustomerId">Null for a walk-in buyer; <paramref name="CustomerName"/> can name them.</param>
public sealed record SaveSalesInvoiceRequest(
    IReadOnlyList<SalesLineRequest> Lines, Guid? CustomerId = null, string? CustomerName = null, DateTime? Date = null, Guid? BranchId = null,
    bool? PricesIncludeTax = null, Discount? BillDiscount = null, string? Notes = null);

public sealed record SalesPaymentRequest(Guid PaymentMethodId, decimal Amount, string? Reference = null);

public sealed record PostSalesInvoiceRequest(IReadOnlyList<SalesPaymentRequest>? Payments);

public sealed record SalesLineResponse(
    Guid Id, int LineNo, Guid ItemId, string ItemCode, string ItemName, string? ItemNameAr, string? HsnSac, string Unit, decimal Factor,
    decimal Quantity, decimal Rate, DiscountKind? DiscountKind, decimal DiscountValue, decimal TaxRate, decimal Gross, decimal DiscountAmount,
    decimal BillDiscountShare, decimal Taxable, decimal TaxAmount, decimal Total, decimal UnitCost, decimal Available, string BaseUnit);

public sealed record SalesPaymentResponse(Guid PaymentMethodId, string MethodName, string MethodKind, decimal Amount, string? Reference);

public sealed record SalesTaxSummary(decimal Rate, decimal Taxable, decimal Cgst, decimal Sgst, decimal Igst, decimal Vat, decimal Tax);

public sealed record SalesInvoiceResponse(
    Guid Id, string Number, DocumentStatus Status, Guid BranchId, string BranchName, DateTime Date, Guid? CustomerId, string CustomerName,
    string? CustomerPhone, string? CustomerTaxNumber, string? CustomerStateCode, bool PricesIncludeTax, bool InterState,
    DiscountKind? BillDiscountKind, decimal BillDiscountValue, string? Notes, IReadOnlyList<SalesLineResponse> Lines,
    IReadOnlyList<SalesPaymentResponse> Payments, IReadOnlyList<SalesTaxSummary> TaxSummary, decimal Subtotal, decimal LineDiscountTotal,
    decimal BillDiscountTotal, decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal, decimal AmountPaid, decimal BalanceDue,
    decimal CostTotal, DateTime? PostedAt,
    // Items that went below zero at the branch when this request posted the invoice.
    IReadOnlyList<Guid> NegativeStockItems);

public sealed record SalesInvoiceListItem(
    Guid Id, string Number, DocumentStatus Status, DateTime Date, string CustomerName, string BranchName, decimal GrandTotal, decimal BalanceDue);

public sealed record SalesInvoicePage(IReadOnlyList<SalesInvoiceListItem> Items, int Total, int Page, int PageSize);

public sealed class SalesInvoiceService(
    AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, IEventOutbox outbox, TaxService tax,
    StockLedger ledger, ICustomerLedger customers, IUserDiscountLimit discountLimit)
{
    /// <summary>Registered by the Orders module (prefix INV); shared by every sales document that prints a tax invoice.</summary>
    public const string DocumentType = "sales.invoice";
    public const string Reference = "sales_invoice";
    public const string WalkInName = "Walk-in customer";
    public const int MaxLines = 300;

    public static readonly Error NotFound = Error.NotFound("sales.not_found", "Sales invoice not found.");
    public static readonly Error ReadOnly = Error.Conflict("sales.read_only", "Posted invoices cannot be changed.");
    public static readonly Error WalkInMustPay = Error.Conflict("sales.walk_in_must_pay", "A walk-in customer must pay the full amount.");

    public async Task<SalesInvoicePage> ListAsync(string? search, DocumentStatus? status, Guid? customerId, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = from s in db.Set<SalesInvoice>()
                    join b in db.Set<Branch>() on s.BranchId equals b.Id
                    where context.AllBranches || context.AllowedBranchIds.Contains(s.BranchId)
                    select new { s, Branch = b.Name };
        if (status is { } st) query = query.Where(x => x.s.Status == st);
        if (customerId is { } c) query = query.Where(x => x.s.CustomerId == c);
        var range = new ReportFilter(From: from, To: to);
        if (range.FromUtc is { } f) query = query.Where(x => x.s.Date >= f);
        if (range.ToExclusiveUtc is { } t) query = query.Where(x => x.s.Date < t);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim().Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x => EF.Functions.ILike(x.s.Number, pattern) || EF.Functions.ILike(x.s.CustomerName, pattern)
                || (x.s.CustomerPhone != null && EF.Functions.ILike(x.s.CustomerPhone, pattern)));
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.s.Date).ThenByDescending(x => x.s.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new SalesInvoiceListItem(x.s.Id, x.s.Number, x.s.Status, x.s.Date, x.s.CustomerName, x.Branch, x.s.GrandTotal, x.s.BalanceDue))
            .ToListAsync(ct);
        return new SalesInvoicePage(rows, total, page, pageSize);
    }

    public async Task<Result<SalesInvoiceResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await LoadAsync(id, ct) is { } invoice ? await ToResponseAsync(invoice, [], ct) : NotFound;

    public async Task<Result<SalesInvoiceResponse>> CreateAsync(SaveSalesInvoiceRequest r, CancellationToken ct)
    {
        var branchId = r.BranchId ?? context.BranchId ?? await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
        if (!context.CanAccessBranch(branchId)) return Error.Forbidden("branch.forbidden", "You cannot use this branch.");
        var invoice = new SalesInvoice { BranchId = branchId };
        if (await ApplyAsync(invoice, r, ct) is { } invalid) return invalid;
        invoice.Number = await numbers.NextAsync(branchId, DocumentType, invoice.Date, ct);
        db.Add(invoice);
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(invoice, [], ct);
    }

    public async Task<Result<SalesInvoiceResponse>> UpdateAsync(Guid id, SaveSalesInvoiceRequest r, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;
        if (await ApplyAsync(invoice, r, ct) is { } invalid) return invalid;
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(invoice, [], ct);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;
        foreach (var line in invoice.Lines.ToList()) db.Remove(line);
        db.Remove(invoice);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<SalesInvoiceResponse>> PostAsync(Guid id, PostSalesInvoiceRequest request, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status == DocumentStatus.Posted) return await ToResponseAsync(invoice, [], ct); // idempotent
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;
        if (invoice.Lines.Count == 0) return new ValidationErrors().Add("lines", "validation.no_lines").ToError()!;

        // Price again with today's rules and check the discounts with the poster's limit.
        if (await PriceAsync(invoice, ct) is { } priceError) return priceError;
        if (await DiscountErrorsAsync(invoice, ct) is { } discountError) return discountError;

        // Payments: active methods, positive amounts, not Credit (the unpaid rest is the credit), no more than the total.
        var payments = request.Payments ?? [];
        var methodIds = payments.Select(p => p.PaymentMethodId).Distinct().ToList();
        var methods = await db.Set<PaymentMethod>().Where(m => methodIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id, ct);
        var errors = new ValidationErrors();
        for (var i = 0; i < payments.Count; i++)
        {
            var p = payments[i];
            var method = methods.GetValueOrDefault(p.PaymentMethodId);
            errors.AddIf(method is null || !method.IsActive || method.Kind == PaymentMethodKind.Credit, $"payments[{i}].paymentMethodId", "validation.invalid_value")
                .AddIf(p.Amount <= 0 || decimal.Round(p.Amount, 2) != p.Amount, $"payments[{i}].amount", "validation.invalid_value")
                .AddIf(p.Reference?.Trim().Length > 64, $"payments[{i}].reference", "validation.too_long");
        }
        var paid = payments.Sum(p => p.Amount);
        errors.AddIf(paid > invoice.GrandTotal, "payments", "validation.overpaid");
        if (errors.ToError() is { } invalid) return invalid;

        var balanceDue = invoice.GrandTotal - paid;
        if (balanceDue > 0)
        {
            if (invoice.CustomerId is not { } customerId) return WalkInMustPay;
            if ((await customers.CheckCreditAsync(customerId, balanceDue, ct)) is { IsFailure: true } credit) return credit.Error;
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var claimed = await db.Database.ExecuteSqlAsync(
            $"""UPDATE sales.sales_invoices SET "Status" = 'Posting' WHERE "Id" = {invoice.Id} AND "Status" = 'Draft'""", ct);
        if (claimed == 0)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return await LoadAsync(id, ct) is { Status: DocumentStatus.Posted } posted ? await ToResponseAsync(posted, [], ct) : ReadOnly;
        }

        // Stock out at the average cost; the cost per line is the cost of goods sold.
        var ordered = invoice.Lines.OrderBy(l => l.LineNo).ToList();
        var results = await ledger.ApplyAsync(ordered.Select(l => new StockMove(invoice.BranchId, l.ItemId, StockTransactionType.Sale,
            -StockMath.RoundQuantity(l.Quantity * l.Factor), null, Reference, invoice.Id, invoice.Number, invoice.Date)).ToList(), ct);
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].UnitCost = results[i].UnitCost;
            ordered[i].CostValue = -results[i].Value;
        }
        invoice.CostTotal = ordered.Sum(l => l.CostValue);

        foreach (var p in payments)
        {
            var method = methods[p.PaymentMethodId];
            invoice.Payments.Add(new SalesInvoicePayment
            {
                SalesInvoiceId = invoice.Id, PaymentMethodId = method.Id, MethodName = method.Name, MethodKind = method.Kind.ToString(),
                Amount = p.Amount, Reference = string.IsNullOrWhiteSpace(p.Reference) ? null : p.Reference.Trim(),
            });
        }
        invoice.AmountPaid = paid;
        invoice.BalanceDue = balanceDue;
        if (balanceDue != 0 && invoice.CustomerId is { } charged) await customers.ChargeAsync(charged, balanceDue, invoice.Number, ct);

        invoice.Status = DocumentStatus.Posted;
        invoice.PostedAt = DateTime.UtcNow;
        invoice.PostedByUserId = context.UserId;
        db.Entry(invoice).Property(s => s.Status).IsModified = true;
        outbox.Add(new SalesInvoicePosted(invoice.Id, invoice.Number, invoice.BranchId, invoice.CustomerId, invoice.Date, invoice.TaxableTotal,
            invoice.TaxTotal, invoice.GrandTotal, invoice.CostTotal, invoice.InterState, balanceDue,
            invoice.Payments.Select(p => new SalesPaymentValue(p.MethodKind, p.MethodName, p.Amount)).ToList(),
            results.Where(r => r.Move.Quantity != 0).Select(r => new StockLineValue(r.Move.ItemId, r.Move.Quantity, r.UnitCost, r.Value)).ToList()));
        audit.Record(AuditActions.SalesInvoicePosted, nameof(SalesInvoice), invoice.Id,
            new { invoice.Number, invoice.GrandTotal, invoice.AmountPaid, invoice.BalanceDue, invoice.CustomerId });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToResponseAsync(invoice, results.Where(r => r.WentNegative).Select(r => r.Move.ItemId).Distinct().ToList(), ct);
    }

    // ---- building and pricing -------------------------------------------------------------------------------------

    private async Task<Error?> ApplyAsync(SalesInvoice invoice, SaveSalesInvoiceRequest r, CancellationToken ct)
    {
        var lines = r.Lines ?? [];
        var ids = lines.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().Include(i => i.Units).Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var customer = r.CustomerId is { } cid ? await db.Set<Customer>().FirstOrDefaultAsync(c => c.Id == cid, ct) : null;
        var settings = await db.Set<CompanySettings>().FirstOrDefaultAsync(ct);

        var errors = new ValidationErrors()
            .AddIf(r.CustomerId is not null && customer is null, "customerId", "validation.invalid_value")
            .AddIf(r.CustomerName?.Trim().Length > 200, "customerName", "validation.too_long")
            .AddIf(lines.Count > MaxLines, "lines", "validation.too_many")
            .AddIf(r.Notes?.Length > 1000, "notes", "validation.too_long")
            .AddIf(r.BillDiscount is { Value: < 0 } || r.BillDiscount is { Kind: DiscountKind.Percent, Value: > 100 }, "billDiscount", "validation.invalid_value");
        if (!await db.Set<Branch>().AnyAsync(b => b.Id == invoice.BranchId && b.Status == BranchStatus.Active, ct)) errors.Add("branchId", "validation.invalid_value");
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!items.TryGetValue(line.ItemId, out var item) || !item.IsActive)
            {
                errors.Add($"lines[{i}].itemId", "validation.invalid_value");
                continue;
            }
            errors.AddIf(line.Quantity <= 0, $"lines[{i}].quantity", "validation.must_be_positive")
                .AddIf(line.Rate < 0, $"lines[{i}].rate", "validation.must_not_be_negative")
                .AddIf(PurchaseLines.FactorOf(item, line.Unit) is null, $"lines[{i}].unit", "validation.invalid_value");
        }
        if (errors.ToError() is { } invalid) return invalid;

        invoice.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        invoice.CustomerId = customer?.Id;
        invoice.CustomerName = customer?.Name ?? (string.IsNullOrWhiteSpace(r.CustomerName) ? WalkInName : r.CustomerName.Trim());
        invoice.CustomerPhone = customer?.Phone;
        invoice.CustomerTaxNumber = customer?.TaxNumber;
        invoice.CustomerStateCode = customer?.StateCode;
        invoice.PricesIncludeTax = r.PricesIncludeTax ?? settings?.PricesIncludeTax ?? true;
        invoice.BillDiscountKind = r.BillDiscount is { Value: > 0 } bd ? bd.Kind : null;
        invoice.BillDiscountValue = r.BillDiscount is { Value: > 0 } bd2 ? bd2.Value : 0m;
        invoice.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();

        foreach (var old in invoice.Lines.ToList())
        {
            invoice.Lines.Remove(old);
            db.Remove(old);
        }
        var defaultRate = settings?.DefaultTaxRate ?? 0m;
        for (var i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            var item = items[l.ItemId];
            var unit = string.IsNullOrWhiteSpace(l.Unit) ? item.BaseUnit : l.Unit.Trim().ToUpperInvariant();
            var factor = PurchaseLines.FactorOf(item, unit)!.Value;
            invoice.Lines.Add(new SalesInvoiceLine
            {
                SalesInvoiceId = invoice.Id,
                LineNo = i + 1,
                ItemId = item.Id,
                Unit = unit,
                Factor = factor,
                Quantity = StockMath.RoundQuantity(l.Quantity),
                Rate = StockMath.RoundCost(l.Rate ?? DefaultPrice(item, unit, factor)),
                DiscountKind = l.Discount is { Value: > 0 } d ? d.Kind : null,
                DiscountValue = l.Discount is { Value: > 0 } d2 ? d2.Value : 0m,
                TaxRate = l.TaxRate ?? item.TaxRate ?? defaultRate,
            });
        }
        return await PriceAsync(invoice, ct) ?? await DiscountErrorsAsync(invoice, ct);
    }

    /// <summary>The unit's own selling price, else the base price × factor.</summary>
    private static decimal DefaultPrice(Item item, string unit, decimal factor) =>
        unit == item.BaseUnit ? item.SellingPrice : item.Units.FirstOrDefault(u => u.Unit == unit)?.SellingPrice ?? item.SellingPrice * factor;

    private async Task<Error?> PriceAsync(SalesInvoice invoice, CancellationToken ct)
    {
        var (taxContext, _) = await tax.DocumentContextAsync(invoice.CustomerStateCode, invoice.CustomerTaxNumber, invoice.PricesIncludeTax, ct);
        invoice.InterState = taxContext.InterState;
        var ordered = invoice.Lines.OrderBy(l => l.LineNo).ToList();
        if (ordered.Count == 0)
        {
            invoice.Subtotal = invoice.LineDiscountTotal = invoice.BillDiscountTotal = invoice.TaxableTotal = invoice.TaxTotal = invoice.GrandTotal = 0;
            return null;
        }
        var bill = invoice.BillDiscountKind is { } kind && invoice.BillDiscountValue > 0 ? new Discount(kind, invoice.BillDiscountValue) : null;
        var result = TaxCalculator.Calculate(
            ordered.Select(l => new TaxLineInput(l.Quantity, l.Rate, l.TaxRate, l.DiscountKind is { } k && l.DiscountValue > 0 ? new Discount(k, l.DiscountValue) : null)).ToList(),
            bill, taxContext);
        if (result.IsFailure) return result.Error;
        for (var i = 0; i < ordered.Count; i++)
        {
            var r = result.Value.Lines[i];
            var l = ordered[i];
            (l.TaxRate, l.Gross, l.DiscountAmount, l.BillDiscountShare, l.Taxable, l.TaxAmount, l.Total) =
                (r.TaxRate, r.Gross, r.LineDiscount, r.BillDiscount, r.Taxable, r.Tax, r.Total);
        }
        invoice.Subtotal = result.Value.Subtotal;
        invoice.LineDiscountTotal = result.Value.LineDiscountTotal;
        invoice.BillDiscountTotal = result.Value.BillDiscountTotal;
        invoice.TaxableTotal = result.Value.TaxableTotal;
        invoice.TaxTotal = result.Value.TaxTotal;
        invoice.GrandTotal = result.Value.GrandTotal;
        return null;
    }

    /// <summary>Spec 5.6: no line discount and no bill discount above the user's role limit (as a percent of what it applies to).</summary>
    private async Task<Error?> DiscountErrorsAsync(SalesInvoice invoice, CancellationToken ct)
    {
        var ordered = invoice.Lines.OrderBy(l => l.LineNo).ToList();
        if (ordered.All(l => l.DiscountAmount == 0) && invoice.BillDiscountTotal == 0) return null;
        var limit = await discountLimit.MaxDiscountPercentAsync(ct);
        var errors = new ValidationErrors();
        for (var i = 0; i < ordered.Count; i++)
        {
            var l = ordered[i];
            errors.AddIf(l.Gross > 0 && l.DiscountAmount / l.Gross * 100m > limit + 0.005m, $"lines[{i}].discount", "validation.discount_over_limit");
        }
        var afterLines = invoice.Subtotal - invoice.LineDiscountTotal;
        errors.AddIf(afterLines > 0 && invoice.BillDiscountTotal / afterLines * 100m > limit + 0.005m, "billDiscount", "validation.discount_over_limit");
        return errors.ToError() is { } e ? e with { Args = new Dictionary<string, object?> { ["maxDiscountPercent"] = limit } } : null;
    }

    // ---- loading and responses ---------------------------------------------------------------------------------

    private Task<SalesInvoice?> LoadAsync(Guid id, CancellationToken ct) =>
        db.Set<SalesInvoice>().Include(s => s.Lines).Include(s => s.Payments)
            .Where(s => context.AllBranches || context.AllowedBranchIds.Contains(s.BranchId))
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    private async Task<SalesInvoiceResponse> ToResponseAsync(SalesInvoice s, IReadOnlyList<Guid> negative, CancellationToken ct)
    {
        var branch = await db.Set<Branch>().Where(b => b.Id == s.BranchId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? "?";
        var ordered = s.Lines.OrderBy(l => l.LineNo).ToList();
        var itemIds = ordered.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);
        var available = await ledger.QuantitiesAsync(ordered.Select(l => (s.BranchId, l.ItemId)), ct);

        // Per-rate tax summary for the printed invoice (CGST/SGST halves, IGST or VAT).
        var regime = (await db.Set<Company>().Where(c => c.Id == context.TenantId).Select(c => c.TaxMode).FirstAsync(ct)).ToRegime();
        var summary = ordered.GroupBy(l => l.TaxRate).OrderBy(g => g.Key).Select(g =>
        {
            var taxable = g.Sum(l => l.Taxable);
            var taxTotal = g.Sum(l => l.TaxAmount);
            return regime switch
            {
                TaxRegime.IndiaGst when s.InterState => new SalesTaxSummary(g.Key, taxable, 0, 0, taxTotal, 0, taxTotal),
                TaxRegime.IndiaGst => new SalesTaxSummary(g.Key, taxable, TaxCalculator.Round(taxTotal / 2), taxTotal - TaxCalculator.Round(taxTotal / 2), 0, 0, taxTotal),
                TaxRegime.GccVat => new SalesTaxSummary(g.Key, taxable, 0, 0, 0, taxTotal, taxTotal),
                _ => new SalesTaxSummary(g.Key, taxable, 0, 0, 0, 0, 0),
            };
        }).ToList();

        return new SalesInvoiceResponse(s.Id, s.Number, s.Status, s.BranchId, branch, s.Date, s.CustomerId, s.CustomerName, s.CustomerPhone,
            s.CustomerTaxNumber, s.CustomerStateCode, s.PricesIncludeTax, s.InterState, s.BillDiscountKind, s.BillDiscountValue, s.Notes,
            ordered.Select(l =>
            {
                var item = items.GetValueOrDefault(l.ItemId);
                return new SalesLineResponse(l.Id, l.LineNo, l.ItemId, item?.Code ?? "?", item?.Name ?? "?", item?.NameAr, item?.HsnSac, l.Unit, l.Factor,
                    l.Quantity, l.Rate, l.DiscountKind, l.DiscountValue, l.TaxRate, l.Gross, l.DiscountAmount, l.BillDiscountShare, l.Taxable, l.TaxAmount,
                    l.Total, l.UnitCost, available.GetValueOrDefault((s.BranchId, l.ItemId)), item?.BaseUnit ?? l.Unit);
            }).ToList(),
            s.Payments.OrderBy(p => p.CreatedAt).Select(p => new SalesPaymentResponse(p.PaymentMethodId, p.MethodName, p.MethodKind, p.Amount, p.Reference)).ToList(),
            summary, s.Subtotal, s.LineDiscountTotal, s.BillDiscountTotal, s.TaxableTotal, s.TaxTotal, s.GrandTotal, s.AmountPaid, s.BalanceDue,
            s.CostTotal, s.PostedAt, negative);
    }
}
