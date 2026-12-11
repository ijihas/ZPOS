// Documents attached to purchases (Figma "Import / Upload Documents"): supplier invoice scans, delivery notes, item
// sheets. PDF, images, Excel and CSV up to 5 MB, checked by their first bytes. Private: downloaded through the API by
// users who can see the document.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Storage;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record AttachmentResponse(Guid Id, string FileName, string ContentType, long Size, DateTime CreatedAt);

public sealed class AttachmentService(AppDbContext db, ITenantContext context, IFileStorage files)
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public const int MaxPerDocument = 20;
    public static readonly string[] DocumentTypes = [PurchaseInvoiceService.Reference, "purchase_order", PurchaseReturnService.Reference];

    public static readonly Error NotFound = Error.NotFound("attachment.not_found", "Attachment not found.");
    public static readonly Error DocumentNotFound = Error.NotFound("document.not_found", "Document not found.");

    public async Task<List<AttachmentResponse>> ListAsync(string documentType, Guid documentId, CancellationToken ct) =>
        await db.Set<DocumentAttachment>().Where(a => a.DocumentType == documentType && a.DocumentId == documentId)
            .OrderBy(a => a.CreatedAt).Select(a => new AttachmentResponse(a.Id, a.FileName, a.ContentType, a.Size, a.CreatedAt)).ToListAsync(ct);

    public async Task<Result<AttachmentResponse>> AddAsync(string documentType, Guid documentId, string fileName, Stream content, long length, CancellationToken ct)
    {
        if (!DocumentTypes.Contains(documentType) || !await DocumentExistsAsync(documentType, documentId, ct)) return DocumentNotFound;
        if (length > MaxBytes) return Invalid("validation.file_too_large");
        if (await db.Set<DocumentAttachment>().CountAsync(a => a.DocumentType == documentType && a.DocumentId == documentId, ct) >= MaxPerDocument)
            return Invalid("validation.too_many");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxBytes) return Invalid("validation.file_too_large");
        var name = Path.GetFileName(fileName ?? "file");
        if (TypeOf(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), name) is not { } type) return Invalid("validation.file_format");

        var attachment = new DocumentAttachment
        {
            DocumentType = documentType,
            DocumentId = documentId,
            FileName = name.Length > 200 ? name[^200..] : name,
            ContentType = type.ContentType,
            Size = buffer.Length,
        };
        attachment.StoragePath = $"attachments/{context.TenantId:N}/{attachment.Id:N}.{type.Extension}";
        buffer.Position = 0;
        await files.SaveAsync(attachment.StoragePath, buffer, ct);
        db.Add(attachment);
        await db.SaveChangesAsync(ct);
        return new AttachmentResponse(attachment.Id, attachment.FileName, attachment.ContentType, attachment.Size, attachment.CreatedAt);
    }

    public async Task<Result<(Stream Content, string ContentType, string FileName)>> OpenAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<DocumentAttachment>().FirstOrDefaultAsync(a => a.Id == id, ct) is not { } a) return NotFound;
        if (!await DocumentExistsAsync(a.DocumentType, a.DocumentId, ct)) return NotFound;
        return await files.OpenAsync(a.StoragePath, ct) is { } stream ? (stream, a.ContentType, a.FileName) : NotFound;
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<DocumentAttachment>().FirstOrDefaultAsync(a => a.Id == id, ct) is not { } a) return NotFound;
        if (!await DocumentExistsAsync(a.DocumentType, a.DocumentId, ct)) return NotFound;
        db.Remove(a);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>The document exists and is in a branch the user can access.</summary>
    private Task<bool> DocumentExistsAsync(string type, Guid id, CancellationToken ct) => type switch
    {
        PurchaseInvoiceService.Reference => db.Set<PurchaseInvoice>().AnyAsync(p => p.Id == id && (context.AllBranches || context.AllowedBranchIds.Contains(p.BranchId)), ct),
        "purchase_order" => db.Set<PurchaseOrder>().AnyAsync(p => p.Id == id && (context.AllBranches || context.AllowedBranchIds.Contains(p.BranchId)), ct),
        PurchaseReturnService.Reference => db.Set<PurchaseReturn>().AnyAsync(p => p.Id == id && (context.AllBranches || context.AllowedBranchIds.Contains(p.BranchId)), ct),
        _ => Task.FromResult(false),
    };

    private static Error Invalid(string code) => Error.Validation(new Dictionary<string, string[]> { ["file"] = [code] });

    /// <summary>PDF, PNG, JPEG, WebP, XLSX (zip) by magic bytes; CSV by extension when the content is plain text.</summary>
    private static (string ContentType, string Extension)? TypeOf(ReadOnlySpan<byte> bytes, string name)
    {
        if (bytes.StartsWith("%PDF-"u8)) return ("application/pdf", "pdf");
        if (Tenancy.Application.LogoFiles.ExtensionOf(bytes) is { } image) return (image == "jpg" ? "image/jpeg" : $"image/{image}", image);
        if (bytes.StartsWith((byte[])[0x50, 0x4B, 0x03, 0x04]) && name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return ("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xlsx");
        if (name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) && bytes.Length > 0 && !bytes[..Math.Min(bytes.Length, 4096)].Contains((byte)0))
            return ("text/csv", "csv");
        return null;
    }
}
