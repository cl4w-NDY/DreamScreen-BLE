namespace DreamScreenBle;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        AppData.Log("Start " + Application.ProductVersion);
        Application.Run(new RemoteForm());
        AppData.Log("Ende");
    }
}

internal static class AppData
{
    public static readonly string Folder = Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DreamScreen-BLE")).FullName;

    private static readonly string LogFile = Path.Combine(Folder, "protokoll.txt");
    private static readonly object Gate = new();

    public static void Log(string message)
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 1_000_000)
                    File.Move(LogFile, Path.Combine(Folder, "protokoll.alt.txt"), overwrite: true);
                File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}{Environment.NewLine}");
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
