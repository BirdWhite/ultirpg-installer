using System.Windows;
using UltiRpgInstaller.ViewModels;
using UltiRpgInstaller.Views;

namespace UltiRpgInstaller;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? manifestOverride = ParseManifestArg(e.Args);
        var viewModel = new MainViewModel(manifestOverride);
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();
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
                return args[i][prefix.Length..];
            }
        }

        return null;
    }
}
