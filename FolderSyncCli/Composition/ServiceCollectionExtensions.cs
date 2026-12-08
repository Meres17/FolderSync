using FolderSync.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncCli.Composition
{
    /// <summary>
    /// 組裝根：共用的分層註冊由 AddFolderSyncCore 處理（設定檔路徑可由 --config 指定），這裡只註冊命令列執行器。
    /// </summary>
    internal static class ServiceCollectionExtensions
    {
        /// <param name="backupGroup">--backup-group 指定的備份分組；null 時依來源與目標的資料夾名稱分組。</param>
        public static IServiceCollection AddFolderSyncCli(this IServiceCollection services, string? configPath, BackupGroup? backupGroup = null)
        {
            if (backupGroup != null)
            {
                services.AddSingleton(backupGroup);
            }

            return services
                .AddFolderSyncCore(configPath)
                .AddPresentation();
        }

        private static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddTransient(sp => new CliRunner(sp.GetRequiredService<FolderSyncService>(), Console.Out, Console.Error));
            return services;
        }
    }
}
