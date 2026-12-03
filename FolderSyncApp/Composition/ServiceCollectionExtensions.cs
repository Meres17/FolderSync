using FolderSync.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncApp.Composition
{
    /// <summary>
    /// 組裝根：共用的分層註冊由 AddFolderSyncCore 處理，這裡只註冊畫面。
    /// </summary>
    internal static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddFolderSync(this IServiceCollection services)
        {
            return services
                .AddFolderSyncCore()
                .AddPresentation();
        }

        private static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            // 錯誤訊息改用畫面上的資料夾稱呼（CLI 沿用預設的來源／目標）
            services.AddSingleton(Terms.Folders);
            services.AddTransient<MainWindow>();
            return services;
        }
    }
}
