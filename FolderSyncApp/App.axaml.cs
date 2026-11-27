using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncApp
{
    public partial class App : Avalonia.Application
    {
        private readonly IServiceProvider? _services;

        /// <summary>
        /// 設計工具專用建構子，執行期請使用帶 IServiceProvider 的建構子。
        /// </summary>
        public App()
        {
        }

        public App(IServiceProvider services)
        {
            _services = services;
        }

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && _services != null)
            {
                desktop.MainWindow = _services.GetRequiredService<MainWindow>();
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
