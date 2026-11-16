namespace TermRecall.Services;

public interface IDocumentPicker
{
    Task<bool> SaveTextAsync(string fileName, string content, CancellationToken cancellationToken);
    Task<string?> OpenTextAsync(CancellationToken cancellationToken);
    Task<bool> SaveBytesAsync(string fileName, byte[] content, CancellationToken cancellationToken);
    Task<byte[]?> OpenBytesAsync(CancellationToken cancellationToken);
    Task<PickedFile?> OpenFileAsync(CancellationToken cancellationToken);
}

public sealed record PickedFile(string Name, byte[] Bytes);
