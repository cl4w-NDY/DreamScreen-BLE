namespace DreamScreenBle;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new RemoteForm());
    }
}

internal static class AppData
{
    public static readonly string Folder = Directory.CreateDirectory(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DreamScreen-BLE")).FullName;
}
