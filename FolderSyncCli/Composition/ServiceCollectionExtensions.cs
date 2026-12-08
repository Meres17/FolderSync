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
        /// <param name="settings">命令列指定、用來取代設定檔的設定（忽略清單、站台等待、保留份數）；null 時完全依設定檔。</param>
        public static IServiceCollection AddFolderSyncCli(this IServiceCollection services, string? configPath, BackupGroup? backupGroup = null, SettingsOverride? settings = null)
        {
            if (backupGroup != null)
            {
                services.AddSingleton(backupGroup);
            }

            services
                .AddFolderSyncCore(configPath)
                .AddPresentation();

            if (settings != null)
            {
                // 後註冊者生效：設定檔照讀，只把命令列有給的項目換掉。
                services.AddSingleton<IAppSettingsRepository>(_ => new OverrideSettingsRepository(new JsonAppSettingsRepository(configPath), settings));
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
