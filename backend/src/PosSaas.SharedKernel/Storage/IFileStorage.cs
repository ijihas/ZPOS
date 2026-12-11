// File storage for uploads (company logos now; receipts and attachments later). The local-disk implementation lives
// in Infrastructure; a cloud store can replace it without touching callers. Paths are relative, forward-slash.
namespace PosSaas.SharedKernel.Storage;

public interface IFileStorage
{
    Task SaveAsync(string path, Stream content, CancellationToken ct = default);

    /// <summary>The file's content, or null when it does not exist.</summary>
    Task<Stream?> OpenAsync(string path, CancellationToken ct = default);

    Task DeleteAsync(string path, CancellationToken ct = default);
}
