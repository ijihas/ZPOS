// Purchase invoices (spec 5.12; Figma purchase invoice screen and dialogs): drafts are saved freely; posting checks every
// field, warns about a duplicate supplier invoice number, then in one transaction adds the stock at cost (taxable amount
// over the base quantity including free goods), adds the total to the supplier's balance, updates the purchase
// order's received quantities and raises PurchaseInvoicePosted. Posting is idempotent: a claimed status makes a
// second post (double click, retry) a no-op. Posted invoices are read-only.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Events;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record SavePurchaseInvoiceRequest(
    Guid SupplierId, string SupplierInvoiceNumber, DateTime SupplierInvoiceDate, IReadOnlyList<PurchaseLineRequest> Lines,
    DateTime? Date = null, Guid? BranchId = null, bool PricesIncludeTax = false, Guid? PurchaseOrderId = null, string? Notes = null);

public sealed record PostPurchaseInvoiceRequest(bool ConfirmDuplicate = false);

public sealed record SupplierRef(Guid Id, string Code, string Name, string? TaxNumber, int PaymentTermsDays);

public sealed record DuplicateInvoice(Guid Id, string Number, DateTime Date, decimal GrandTotal, DocumentStatus Status);

public sealed record PurchaseInvoiceResponse(
    Guid Id, string Number, DocumentStatus Status, Guid BranchId, string BranchName, SupplierRef Supplier, string SupplierInvoiceNumber,
    DateTime SupplierInvoiceDate, DateTime Date, DateTime? DueDate, bool PricesIncludeTax, bool InterState, Guid? PurchaseOrderId,
    string? PurchaseOrderNumber, string? Notes, IReadOnlyList<PurchaseLineResponse> Lines, decimal Subtotal, decimal DiscountTotal,
    decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal, decimal TotalQuantity, decimal TotalFreeQuantity, DateTime? PostedAt,
    int AttachmentCount, DuplicateInvoice? DuplicateOf);

public sealed record PurchaseInvoiceListItem(
    Guid Id, string Number, DocumentStatus Status, DateTime Date, string SupplierName, string SupplierInvoiceNumber, string BranchName,
    int LineCount, decimal GrandTotal);

public sealed record PurchaseInvoicePage(IReadOnlyList<PurchaseInvoiceListItem> Items, int Total, int Page, int PageSize);

public sealed class PurchaseInvoiceService(
    AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, IEventOutbox outbox,
    PurchaseLines lines, StockLedger ledger)
{
    public const string DocumentType = "inventory.purchase_invoice";
    public const string Reference = "purchase_invoice";

    public static readonly Error NotFound = Error.NotFound("purchase.not_found", "Purchase invoice not found.");
    public static readonly Error ReadOnly = Error.Conflict("purchase.read_only", "Posted invoices cannot be changed.");
    public static readonly Error BranchNotAllowed = Error.Forbidden("branch.forbidden", "You cannot use this branch.");

    public static Error Duplicate(DuplicateInvoice d) => Error.Conflict("purchase.duplicate_invoice",
        "This supplier invoice number was already entered.",
        new Dictionary<string, object?> { ["invoiceId"] = d.Id, ["number"] = d.Number, ["date"] = d.Date, ["grandTotal"] = d.GrandTotal, ["invoiceStatus"] = d.Status.ToString() });

    public async Task<PurchaseInvoicePage> ListAsync(string? search, DocumentStatus? status, Guid? supplierId, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = from p in db.Set<PurchaseInvoice>()
                    join s in db.Set<Supplier>() on p.SupplierId equals s.Id
                    join b in db.Set<Branch>() on p.BranchId equals b.Id
                    select new { p, Supplier = s.Name, Branch = b.Name };
        query = query.Where(x => context.AllBranches || context.AllowedBranchIds.Contains(x.p.BranchId));
        if (status is { } st) query = query.Where(x => x.p.Status == st);
        if (supplierId is { } sid) query = query.Where(x => x.p.SupplierId == sid);
        var range = new ReportFilter(From: from, To: to);
        if (range.FromUtc is { } f) query = query.Where(x => x.p.Date >= f);
        if (range.ToExclusiveUtc is { } t) query = query.Where(x => x.p.Date < t);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim().Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x => EF.Functions.ILike(x.p.Number, pattern) || EF.Functions.ILike(x.p.SupplierInvoiceNumber, pattern)
                || EF.Functions.ILike(x.Supplier, pattern));
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.p.Date).ThenByDescending(x => x.p.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new PurchaseInvoiceListItem(x.p.Id, x.p.Number, x.p.Status, x.p.Date, x.Supplier, x.p.SupplierInvoiceNumber, x.Branch,
                x.p.Lines.Count, x.p.GrandTotal))
            .ToListAsync(ct);
        return new PurchaseInvoicePage(rows, total, page, pageSize);
    }

    public async Task<Result<PurchaseInvoiceResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await LoadAsync(id, ct) is { } invoice ? await ToResponseAsync(invoice, ct) : NotFound;

    /// <summary>Another live invoice of the supplier with this number (Figma "Possible Duplicate Invoice").</summary>
    public async Task<DuplicateInvoice?> FindDuplicateAsync(Guid supplierId, string supplierInvoiceNumber, Guid? exceptId, CancellationToken ct)
    {
        var number = supplierInvoiceNumber.Trim().ToLower();
        return await db.Set<PurchaseInvoice>()
            .Where(p => p.SupplierId == supplierId && p.SupplierInvoiceNumber.ToLower() == number && p.Id != exceptId && p.Status != DocumentStatus.Cancelled)
            .OrderBy(p => p.CreatedAt)
            .Select(p => new DuplicateInvoice(p.Id, p.Number, p.Date, p.GrandTotal, p.Status))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Result<PurchaseInvoiceResponse>> CreateAsync(SavePurchaseInvoiceRequest request, CancellationToken ct)
    {
        var branchId = request.BranchId ?? context.BranchId ?? await HeadOfficeAsync(ct);
        if (!context.CanAccessBranch(branchId)) return BranchNotAllowed;
        var invoice = new PurchaseInvoice { BranchId = branchId };
        if (await ApplyAsync(invoice, request, ct) is { } invalid) return invalid;
        invoice.Number = await numbers.NextAsync(branchId, DocumentType, invoice.Date, ct);
        db.Add(invoice);
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(invoice, ct);
    }

    public async Task<Result<PurchaseInvoiceResponse>> UpdateAsync(Guid id, SavePurchaseInvoiceRequest request, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;
        if (request.BranchId is { } branch && branch != invoice.BranchId)
        {
            if (!context.CanAccessBranch(branch)) return BranchNotAllowed;
            invoice.BranchId = branch;
        }
        if (await ApplyAsync(invoice, request, ct) is { } invalid) return invalid;
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(invoice, ct);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;
        db.Remove(invoice);
        foreach (var line in invoice.Lines.ToList()) db.Remove(line);
        audit.Record(AuditActions.PurchaseDraftDeleted, nameof(PurchaseInvoice), invoice.Id, new { invoice.Number });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<PurchaseInvoiceResponse>> PostAsync(Guid id, PostPurchaseInvoiceRequest request, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } invoice) return NotFound;
        if (invoice.Status == DocumentStatus.Posted) return await ToResponseAsync(invoice, ct); // idempotent
        if (invoice.Status != DocumentStatus.Draft) return ReadOnly;

        // Everything the "Unable to Post Invoice" dialog lists, in one response.
        var supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == invoice.SupplierId, ct);
        var errors = new ValidationErrors()
            .AddIf(supplier is null, "supplierId", "validation.required")
            .AddIf(string.IsNullOrWhiteSpace(invoice.SupplierInvoiceNumber), "supplierInvoiceNumber", "validation.required")
            .AddIf(invoice.Lines.Count == 0, "lines", "validation.no_lines");
        foreach (var line in invoice.Lines.OrderBy(l => l.LineNo))
            errors.AddIf(line.Quantity <= 0, $"lines[{line.LineNo - 1}].quantity", "validation.must_be_positive");
        if (errors.ToError() is { } invalid) return invalid;

        if (!request.ConfirmDuplicate && await FindDuplicateAsync(invoice.SupplierId, invoice.SupplierInvoiceNumber, invoice.Id, ct) is { } duplicate)
            return Duplicate(duplicate);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Claim the invoice: only one request moves it out of Draft.
        var claimed = await db.Database.ExecuteSqlAsync(
            $"""UPDATE inventory.purchase_invoices SET "Status" = 'Posting' WHERE "Id" = {invoice.Id} AND "Status" = 'Draft'""", ct);
        if (claimed == 0)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return await LoadAsync(id, ct) is { Status: DocumentStatus.Posted } posted ? await ToResponseAsync(posted, ct) : ReadOnly;
        }

        // Price again with today's rules (the server is the source of truth), then move the stock.
        if (await lines.PriceAsync(invoice, invoice.Lines.OrderBy(l => l.LineNo).ToList(), supplier!, ct) is { } priceError) return priceError;
        var items = await db.Set<Item>().Where(i => invoice.Lines.Select(l => l.ItemId).Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var moves = new List<StockMove>();
        foreach (var line in invoice.Lines.OrderBy(l => l.LineNo))
        {
            var baseQuantity = StockMath.RoundQuantity((line.Quantity + line.FreeQuantity) * line.Factor);
            // Cost excludes tax (input tax is recoverable); free goods spread the cost over more units.
            line.UnitCost = baseQuantity > 0 ? StockMath.RoundCost(line.Taxable / baseQuantity) : 0m;
            if (items.TryGetValue(line.ItemId, out var item) && line.Quantity > 0) item.PurchasePrice = StockMath.RoundCost(line.Taxable / (line.Quantity * line.Factor));
            moves.Add(new StockMove(invoice.BranchId, line.ItemId, StockTransactionType.Purchase, baseQuantity, line.UnitCost, Reference, invoice.Id,
                invoice.Number, invoice.Date));
        }
        var results = await ledger.ApplyAsync(moves, ct);

        await db.Database.ExecuteSqlAsync(
            $"""UPDATE inventory.suppliers SET "Balance" = "Balance" + {invoice.GrandTotal} WHERE "Id" = {invoice.SupplierId}""", ct);
        await ReceiveOnOrderAsync(invoice, ct);

        invoice.Status = DocumentStatus.Posted;
        invoice.PostedAt = DateTime.UtcNow;
        invoice.PostedByUserId = context.UserId;
        invoice.DuplicateConfirmed = request.ConfirmDuplicate;
        db.Entry(invoice).Property(p => p.Status).IsModified = true;
        outbox.Add(new PurchaseInvoicePosted(invoice.Id, invoice.Number, invoice.BranchId, invoice.SupplierId, invoice.Date, invoice.TaxableTotal,
            invoice.TaxTotal, invoice.GrandTotal, invoice.InterState,
            results.Where(r => r.Move.Quantity != 0).Select(r => new StockLineValue(r.Move.ItemId, r.Move.Quantity, r.UnitCost, r.Value)).ToList()));
        audit.Record(AuditActions.PurchasePosted, nameof(PurchaseInvoice), invoice.Id,
            new { invoice.Number, invoice.SupplierInvoiceNumber, invoice.GrandTotal, duplicateConfirmed = request.ConfirmDuplicate });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToResponseAsync(invoice, ct);
    }

    /// <summary>Adds the received quantities to the order's lines and closes the order when nothing is left open.</summary>
    private async Task ReceiveOnOrderAsync(PurchaseInvoice invoice, CancellationToken ct)
    {
        var orderLineIds = invoice.Lines.Where(l => l.PurchaseOrderLineId != null).Select(l => l.PurchaseOrderLineId!.Value).ToList();
        if (orderLineIds.Count == 0) return;
        var orderLines = await db.Set<PurchaseOrderLine>().Where(l => orderLineIds.Contains(l.Id)).ToListAsync(ct);
        foreach (var line in invoice.Lines.Where(l => l.PurchaseOrderLineId != null))
        {
            var orderLine = orderLines.FirstOrDefault(o => o.Id == line.PurchaseOrderLineId);
            if (orderLine is null) continue;
            // Convert to the order line's unit.
            orderLine.ReceivedQuantity = StockMath.RoundQuantity(orderLine.ReceivedQuantity + line.Quantity * line.Factor / orderLine.Factor);
        }
        foreach (var orderId in orderLines.Select(l => l.PurchaseOrderId).Distinct())
        {
            var order = await db.Set<PurchaseOrder>().Include(o => o.Lines).FirstAsync(o => o.Id == orderId, ct);
            if (order.Status == PurchaseOrderStatus.Open && order.Lines.All(l => l.ReceivedQuantity >= l.Quantity)) order.Status = PurchaseOrderStatus.Closed;
        }
    }

    private async Task<Error?> ApplyAsync(PurchaseInvoice invoice, SavePurchaseInvoiceRequest r, CancellationToken ct)
    {
        var supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == r.SupplierId, ct);
        var requestLines = r.Lines ?? [];
        var (items, errors) = await lines.CheckAsync(requestLines, ct);
        errors
            .AddIf(supplier is null, "supplierId", "validation.required")
            .AddIf(string.IsNullOrWhiteSpace(r.SupplierInvoiceNumber), "supplierInvoiceNumber", "validation.required")
            .AddIf(r.SupplierInvoiceNumber?.Trim().Length > 64, "supplierInvoiceNumber", "validation.too_long")
            .AddIf(r.SupplierInvoiceDate == default, "supplierInvoiceDate", "validation.required")
            .AddIf(r.Notes?.Length > 1000, "notes", "validation.too_long");
        if (!await db.Set<Branch>().AnyAsync(b => b.Id == invoice.BranchId && b.Status == BranchStatus.Active, ct)) errors.Add("branchId", "validation.invalid_value");
        if (r.PurchaseOrderId is { } orderId && !await db.Set<PurchaseOrder>().AnyAsync(o => o.Id == orderId && o.SupplierId == r.SupplierId, ct))
            errors.Add("purchaseOrderId", "validation.invalid_value");
        if (errors.ToError() is { } invalid) return invalid;

        invoice.SupplierId = supplier!.Id;
        invoice.SupplierInvoiceNumber = r.SupplierInvoiceNumber.Trim();
        invoice.SupplierInvoiceDate = DateTime.SpecifyKind(r.SupplierInvoiceDate.Date, DateTimeKind.Utc);
        invoice.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        invoice.DueDate = invoice.Date.AddDays(supplier.PaymentTermsDays);
        invoice.PricesIncludeTax = r.PricesIncludeTax;
        invoice.PurchaseOrderId = r.PurchaseOrderId;
        invoice.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();

        // Replace the lines (drafts only), keeping nothing: lines have no identity worth keeping before posting.
        foreach (var old in invoice.Lines.ToList())
        {
            invoice.Lines.Remove(old);
            db.Remove(old);
        }
        var defaultRate = await lines.DefaultRateAsync(supplier, ct);
        for (var i = 0; i < requestLines.Count; i++)
        {
            var line = new PurchaseInvoiceLine { PurchaseInvoiceId = invoice.Id, FreeQuantity = StockMath.RoundQuantity(requestLines[i].FreeQuantity),
                PurchaseOrderLineId = requestLines[i].PurchaseOrderLineId };
            PurchaseLines.Fill(line, requestLines[i], items[requestLines[i].ItemId], i + 1, defaultRate);
            invoice.Lines.Add(line);
        }
        return await lines.PriceAsync(invoice, invoice.Lines, supplier, ct);
    }

    private Task<PurchaseInvoice?> LoadAsync(Guid id, CancellationToken ct) =>
        db.Set<PurchaseInvoice>().Include(p => p.Lines)
            .Where(p => context.AllBranches || context.AllowedBranchIds.Contains(p.BranchId))
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    private async Task<PurchaseInvoiceResponse> ToResponseAsync(PurchaseInvoice p, CancellationToken ct)
    {
        var supplier = await db.Set<Supplier>().FirstAsync(s => s.Id == p.SupplierId, ct);
        var branch = await db.Set<Branch>().Where(b => b.Id == p.BranchId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? "?";
        var itemIds = p.Lines.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var orderNumber = p.PurchaseOrderId is { } o ? await db.Set<PurchaseOrder>().Where(x => x.Id == o).Select(x => x.Number).FirstOrDefaultAsync(ct) : null;
        var attachments = await db.Set<DocumentAttachment>().CountAsync(a => a.DocumentType == Reference && a.DocumentId == p.Id, ct);
        var duplicate = p.Status == DocumentStatus.Draft && !string.IsNullOrWhiteSpace(p.SupplierInvoiceNumber)
            ? await FindDuplicateAsync(p.SupplierId, p.SupplierInvoiceNumber, p.Id, ct)
            : null;
        var ordered = p.Lines.OrderBy(l => l.LineNo).ToList();
        return new PurchaseInvoiceResponse(p.Id, p.Number, p.Status, p.BranchId, branch,
            new SupplierRef(supplier.Id, supplier.Code, supplier.Name, supplier.TaxNumber, supplier.PaymentTermsDays),
            p.SupplierInvoiceNumber, p.SupplierInvoiceDate, p.Date, p.DueDate, p.PricesIncludeTax, p.InterState, p.PurchaseOrderId, orderNumber, p.Notes,
            ordered.Select(l => PurchaseLines.ToResponse(l, items.GetValueOrDefault(l.ItemId), l.FreeQuantity, l.UnitCost, l.PurchaseOrderLineId)).ToList(),
            p.Subtotal, p.DiscountTotal, p.TaxableTotal, p.TaxTotal, p.GrandTotal, ordered.Sum(l => l.Quantity), ordered.Sum(l => l.FreeQuantity),
            p.PostedAt, attachments, duplicate);
    }

    private async Task<Guid> HeadOfficeAsync(CancellationToken ct) => await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
}
