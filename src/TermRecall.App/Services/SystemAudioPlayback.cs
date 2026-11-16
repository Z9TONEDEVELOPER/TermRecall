using System.Diagnostics;

namespace TermRecall.Services;

public interface IAudioPlayback
{
    void Play(string path);
}

public sealed class SystemAudioPlayback : IAudioPlayback
{
    public void Play(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Звуковой файл не найден.", path);
        }

        if (OperatingSystem.IsWindows())
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return;
        }

        var start = new ProcessStartInfo(OperatingSystem.IsMacOS() ? "afplay" : "xdg-open")
        {
            UseShellExecute = false
        };
        start.ArgumentList.Add(path);
        Process.Start(start);
    }
}
