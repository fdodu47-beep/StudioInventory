using System.Globalization;

namespace FUStudioInventar.Services;

/// <summary>Einfaches Protokoll für Online-Abfragen: %LOCALAPPDATA%\FUStudioInventar\online.log</summary>
public static class OnlineLog
{
    private static readonly object Gate = new();

    public static string FilePath => Path.Combine(App.Db.DataDir, "online.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                var path = FilePath;
                if (File.Exists(path) && new FileInfo(path).Length > 1_000_000)
                    File.Move(path, path + ".old", true);
                File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message + Environment.NewLine);
            }
        }
        catch { /* Protokoll ist nicht kritisch */ }
    }
}
