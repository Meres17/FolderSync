using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncCli.Composition
{
    /// <summary>
    /// 組裝根：與 GUI 相同的分層註冊，差在設定檔路徑可由 --config 指定、輸出改為主控台。
    /// </summary>
    internal static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddFolderSyncCli(this IServiceCollection services, string? configPath)
        {
            return services
                .AddInfrastructure(configPath)
                .AddDomain()
                .AddApplication()
                .AddPresentation();
        }

        private static IServiceCollection AddInfrastructure(this IServiceCollection services, string? configPath)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IAppSettingsRepository>(_ => new JsonAppSettingsRepository(configPath));
            services.AddSingleton<IAuditLog>(sp => new FileAuditLog(clock: sp.GetRequiredService<TimeProvider>()));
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
            return services;
        }

        private static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddTransient(sp => new CliRunner(sp.GetRequiredService<FolderSyncService>(), Console.Out, Console.Error));
            return services;
        }
    }
}
