using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace TermRecall.Services;

public sealed class AvaloniaDocumentPicker : IDocumentPicker
{
    public async Task<bool> SaveTextAsync(string fileName, string content, CancellationToken cancellationToken)
        => await SaveBytesAsync(fileName, Encoding.UTF8.GetBytes(content), cancellationToken);

    public async Task<string?> OpenTextAsync(CancellationToken cancellationToken)
    {
        var bytes = await OpenBytesAsync(cancellationToken);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    public async Task<bool> SaveBytesAsync(string fileName, byte[] content, CancellationToken cancellationToken)
    {
        var provider = Provider();
        if (provider is null)
        {
            await WriteFallbackAsync(fileName, content, cancellationToken);
            return true;
        }

        var extension = Path.GetExtension(fileName).TrimStart('.');
        var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить",
            SuggestedFileName = fileName,
            FileTypeChoices = [new FilePickerFileType(extension) { Patterns = ["*." + extension] }]
        });
        if (file is null)
        {
            return false;
        }

        await using var stream = await file.OpenWriteAsync();
        await stream.WriteAsync(content, cancellationToken);
        return true;
    }

    public async Task<byte[]?> OpenBytesAsync(CancellationToken cancellationToken)
    {
        var provider = Provider();
        if (provider is null)
        {
            return null;
        }

        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Открыть",
            AllowMultiple = false
        });
        var file = files.Count > 0 ? files[0] : null;
        if (file is null)
        {
            return null;
        }

        await using var stream = await file.OpenReadAsync();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, cancellationToken);
        return memory.ToArray();
    }

    public async Task<PickedFile?> OpenFileAsync(CancellationToken cancellationToken)
    {
        var provider = Provider();
        if (provider is null)
        {
            return null;
        }

        var files = await provider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Выбрать файл",
            AllowMultiple = false
        });
        var file = files.Count > 0 ? files[0] : null;
        if (file is null)
        {
            return null;
        }

        await using var stream = await file.OpenReadAsync();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, cancellationToken);
        var name = string.IsNullOrWhiteSpace(file.Name) ? "file.bin" : file.Name;
        return new PickedFile(name, memory.ToArray());
    }

    private static IStorageProvider? Provider()
    {
        if (global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow?.StorageProvider;
        }

        if (global::Avalonia.Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime single && single.MainView is not null)
        {
            return TopLevel.GetTopLevel(single.MainView)?.StorageProvider;
        }

        return null;
    }

    private static async Task WriteFallbackAsync(string fileName, byte[] content, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TermRecall", "exports");
        Directory.CreateDirectory(directory);
        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), content, cancellationToken);
    }
}
