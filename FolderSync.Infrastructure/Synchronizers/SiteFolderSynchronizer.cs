namespace FolderSync.Infrastructure.Synchronizers
{
    internal class SiteFolderSynchronizer : IFolderSynchronizer
    {
        private readonly IFolderSynchronizer _inner;
        private readonly ISiteOfflineSwitch _site;
        private readonly int _offlineDelayMs;

        public SiteFolderSynchronizer(IFolderSynchronizer inner, ISiteOfflineSwitch site, int offlineDelayMs)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _site = site ?? throw new ArgumentNullException(nameof(site));
            _offlineDelayMs = offlineDelayMs;
        }

        public Task ApplyAsync(IReadOnlyList<FileStatus> changes, string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            ReportOfflineWait(progress);
            return WithSiteOfflineAsync(destDir, () => _inner.ApplyAsync(changes, sourceDir, destDir, progress));
        }

        public Task RollbackAsync(string backupDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            ReportOfflineWait(progress);
            return WithSiteOfflineAsync(destDir, () => _inner.RollbackAsync(backupDir, destDir, progress));
        }

        private void ReportOfflineWait(IProgress<SyncProgress>? progress)
        {
            progress?.Report(new SyncProgress($"站台離線，等待 {_offlineDelayMs / 1000.0:0.#} 秒", 0, 0));
        }

        internal virtual async Task WithSiteOfflineAsync(string siteDir, Func<Task> action)
        {
            try
            {
                _site.TakeOffline(siteDir);
                await Task.Delay(_offlineDelayMs);
                await action();
            }
            finally
            {
                _site.BringOnline(siteDir);
            }
        }
    }
}
