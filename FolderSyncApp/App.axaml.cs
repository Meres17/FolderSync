using Avalonia;
using Avalonia.Controls;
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
                desktop.MainWindow = CreateMainWindow(_services);
            }

            base.OnFrameworkInitializationCompleted();
        }

        // 建立主畫面時就會讀設定檔；格式錯誤改顯示錯誤訊息，按確定後結束程式。
        private static Window CreateMainWindow(IServiceProvider services)
        {
            try
            {
                return services.GetRequiredService<MainWindow>();
            }
            catch (DomainException ex)
            {
                return new MessageDialog(ex.Message, withCancel: false) { Title = "FolderSync" };
            }
        }
    }
}
