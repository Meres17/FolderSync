using FolderSync.Application.Services;
using FolderSync.Domain.FileSystem;
using FolderSync.Domain.Logging;
using FolderSync.Domain.Repositories;
using FolderSync.Domain.Services;
using FolderSync.Domain.Sites;
using FolderSync.Domain.Synchronization;
using FolderSync.Infrastructure.Diagnostics;
using FolderSync.Infrastructure.Logging;
using FolderSync.Infrastructure.Repositories;
using FolderSync.Infrastructure.Scanning;
using FolderSync.Infrastructure.Sites;
using FolderSync.Infrastructure.Synchronizers;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSync.Composition
{
    /// <summary>
    /// GUI、WinForms、CLI 共用的組裝：依層註冊 Infrastructure、Domain、Application；
    /// 各程式只另外註冊自己的畫面或命令列執行器，新增服務只改這裡一處。
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <param name="configPath">設定檔路徑；null 時讀執行檔旁的 appsettings.json。</param>
        public static IServiceCollection AddFolderSyncCore(this IServiceCollection services, string? configPath = null)
        {
            return services
                .AddInfrastructure(configPath)
                .AddDomain()
                .AddApplication();
        }

        private static IServiceCollection AddInfrastructure(this IServiceCollection services, string? configPath)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IAppSettingsRepository>(_ => new JsonAppSettingsRepository(configPath));
            services.AddSingleton<IAuditLog>(sp => new FileAuditLog(clock: sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton(sp => new EnvironmentReport(sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton<IDirectoryProbe, FileSystemDirectoryProbe>();
            services.AddSingleton<IFolderScanner, FolderScanner>();
            services.AddSingleton<IFileHasher, Sha256FileHasher>();
            services.AddSingleton<IFileOperations, FileOperations>();
            services.AddSingleton<ISiteController, SiteController>();
            services.AddTransient<IBackupRepository, FileSystemBackupRepository>();
            services.AddTransient<IFolderSynchronizerFactory, FolderSynchronizerFactory>();
            return services;
        }

        private static IServiceCollection AddDomain(this IServiceCollection services)
        {
            services.AddSingleton<AppSettingsProvider>();
            services.AddSingleton<FolderComparer>();
            services.AddTransient<FolderDiffService>();
            return services;
        }

        private static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddTransient<FolderSynchronizationService>();
            services.AddTransient<FolderSyncService>();
            services.AddTransient<AppSettingsService>();
            return services;
        }
    }
}
