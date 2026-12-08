using FolderSync.Composition;
using FolderSync.Domain.Repositories;
using FolderSync.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncCli.Composition
{
    /// <summary>
    /// 組裝根：共用的分層註冊由 AddFolderSyncCore 處理（設定檔路徑可由 --config 指定），這裡只註冊命令列執行器。
    /// </summary>
    internal static class ServiceCollectionExtensions
    {
        /// <param name="backupGroup">--backup-group 指定的備份分組；null 時依來源與目標的資料夾名稱分組。</param>
        /// <param name="ignore">--ignore-files、--ignore-folders 指定的忽略清單；null 時完全依設定檔。</param>
        public static IServiceCollection AddFolderSyncCli(this IServiceCollection services, string? configPath, BackupGroup? backupGroup = null, IgnoreOverride? ignore = null)
        {
            if (backupGroup != null)
            {
                services.AddSingleton(backupGroup);
            }

            services
                .AddFolderSyncCore(configPath)
                .AddPresentation();

            if (ignore != null)
            {
                // 後註冊者生效：設定檔照讀，只把忽略清單換成命令列給的。
                services.AddSingleton<IAppSettingsRepository>(_ => new IgnoreOverrideSettingsRepository(new JsonAppSettingsRepository(configPath), ignore));
            }

            return services;
        }

        private static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddTransient(sp => new CliRunner(sp.GetRequiredService<FolderSyncService>(), Console.Out, Console.Error));
            return services;
        }
    }
}
