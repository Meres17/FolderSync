using Avalonia;
using FolderSyncApp.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncApp
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            using var provider = new ServiceCollection().AddFolderSync().BuildServiceProvider();
            provider.GetRequiredService<EnvironmentReport>().Write();
            AppBuilder.Configure(() => new App(provider))
                .UseWin32()
                .UseSkia()
                .UseHarfBuzz()
                .StartWithClassicDesktopLifetime(args);
        }
    }
}
