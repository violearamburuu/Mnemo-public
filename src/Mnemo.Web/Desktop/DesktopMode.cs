using System.Diagnostics;

namespace Mnemo.Web.Desktop;

public static class DesktopMode
{
    public const string Setting = "Mnemo:Desktop";
    public const string SettingsFileName = "appsettings.Desktop.json";
    public const string Url = "http://localhost:5299";
    public const string AllowedHosts = "localhost;127.0.0.1;[::1]";

    private const string SingleInstanceName = "Mnemo.Desktop.SingleInstance";

    public static bool IsOn(IConfiguration configuration) => configuration.GetValue<bool>(Setting);

    public static string DefaultFolder(string name) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mnemo", name);

    public static Mutex? TryClaimSingleInstance()
    {
        var mutex = new Mutex(initiallyOwned: true, SingleInstanceName, out var createdNew);
        if (createdNew)
        {
            return mutex;
        }

        mutex.Dispose();
        return null;
    }

    public static void OpenBrowser()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Console.WriteLine($"Abrí {Url} en el navegador.");
        }
    }
}
