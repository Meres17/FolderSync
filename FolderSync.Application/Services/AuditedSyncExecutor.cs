namespace FolderSync.Application.Services
{
    /// <summary>
    /// 依模式執行同步（套用／還原）並管理備份紀錄，並記錄操作稽核。
    /// </summary>
    public class AuditedSyncExecutor
    {
        private readonly IFolderSynchronizerFactory _factory;
        private readonly IBackupRepository _backups;
        private readonly IAuditLog _log;

        // 資料夾模式不會讓站台下線，檔案被占用多半是把執行中的站台當資料夾更新；提示用語依程式而異。
        private readonly string _folderModeLockedHint;

        /// <param name="terms">提示用語；未注入時用 <see cref="FolderTerms.Default"/>。</param>
        public AuditedSyncExecutor(IFolderSynchronizerFactory factory, IBackupRepository backups, IAuditLog log, FolderTerms? terms = null)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _backups = backups ?? throw new ArgumentNullException(nameof(backups));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _folderModeLockedHint = (terms ?? FolderTerms.Default).FolderModeLockedHint;
        }

        public IReadOnlyList<SyncMode> Modes => _factory.Modes;

        public async Task ApplyAsync(IReadOnlyList<FileStatus> changes, string sourceDir, string destDir, SyncMode mode, IProgress<SyncProgress>? progress = null)
        {
            _log.Info($"更新開始：{sourceDir} → {destDir}（{mode}，{changes.Count} 個檔案）");
            try
            {
                await _factory.Create(mode).ApplyAsync(changes, sourceDir, destDir, progress);
                _log.Info($"更新完成：{destDir}");
            }
            catch (Exception ex)
            {
                _log.Error($"更新失敗：{destDir}", ex);
                if (ex is FileLockedException locked && mode == SyncMode.資料夾)
                    throw locked.WithHint(_folderModeLockedHint);
                throw;
            }
        }

        public async Task RollbackAsync(string backupDir, string destDir, SyncMode mode, IProgress<SyncProgress>? progress = null)
        {
            _log.Info($"還原開始：{backupDir} → {destDir}（{mode}）");
            try
            {
                await _factory.Create(mode).RollbackAsync(backupDir, destDir, progress);
                _log.Info($"還原完成：{destDir}");
            }
            catch (Exception ex)
            {
                _log.Error($"還原失敗：{destDir}", ex);
                if (ex is FileLockedException locked && mode == SyncMode.資料夾)
                    throw locked.WithHint(_folderModeLockedHint);
                throw;
            }
        }

        public IReadOnlyList<BackupFolder> ListBackups(string sourceDir, string destDir)
        {
            return _backups.ListBackups(sourceDir, destDir);
        }

        public void DeleteBackup(string fullPath)
        {
            _backups.DeleteBackup(fullPath);
            _log.Info($"刪除備份：{fullPath}");
        }
    }
}
