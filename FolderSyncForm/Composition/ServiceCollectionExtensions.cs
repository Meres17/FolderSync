using FolderSync.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncForm.Composition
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
            services.AddTransient<Forms.FolderSyncForm>();
            return services;
        }
    }
}
