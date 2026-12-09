using System.Net;
using System.Windows;
using UltiRpgInstaller.ViewModels;
using UltiRpgInstaller.Views;

namespace UltiRpgInstaller;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        ConfigureTls();
        base.OnStartup(e);

        string? manifestOverride = ParseManifestArg(e.Args);
        var viewModel = new MainViewModel(manifestOverride);
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();
    }

    private static void ConfigureTls()
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)12288; // Tls13
        }
        catch
        {
            // TLS 1.3 not available on older Windows builds; TLS 1.2 remains enabled.
        }
    }

    private static string? ParseManifestArg(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--manifest", StringComparison.OrdinalIgnoreCase) &&
                i + 1 < args.Length)
            {
                return args[i + 1];
            }

            const string prefix = "--manifest=";
            if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return args[i].Substring(prefix.Length);
            }
        }

        return null;
    }
}
