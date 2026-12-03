
namespace FolderSync.Application.Services
{
    public class FolderSyncService
    {
        private readonly FolderDiffService _diff;
        private readonly AuditedSyncExecutor _sync;
        private readonly IDirectoryProbe _directories;
        private readonly FolderTerms _terms;

        /// <param name="terms">錯誤訊息的資料夾稱呼；未注入時用 <see cref="FolderTerms.Default"/>。</param>
        public FolderSyncService(FolderDiffService diff, AuditedSyncExecutor sync, IDirectoryProbe directories, FolderTerms? terms = null)
        {
            _diff = diff ?? throw new ArgumentNullException(nameof(diff));
            _sync = sync ?? throw new ArgumentNullException(nameof(sync));
            _directories = directories ?? throw new ArgumentNullException(nameof(directories));
            _terms = terms ?? FolderTerms.Default;
        }

        public IReadOnlyList<SyncMode> GetSyncModes()
        {
            return _sync.Modes;
        }

        /// <summary>
        /// 填入路徑當下提示用：資料夾是否存在。執行作業時仍會再檢查一次（資料夾可能在之後被刪）。
        /// </summary>
        public bool FolderExists(string path)
        {
            return _directories.Exists(Path.TrimEndingDirectorySeparator(path.Trim()));
        }

        public List<FileStatus> GetDiffFiles(string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            return _diff.GetDiff(RequireExisting(sourceDir, _terms.Source), RequireExisting(destDir, _terms.Dest), progress);
        }

        /// <summary>
        /// 掃描一次產生更新計畫（含略過清單）供確認；沒有變更時直接擋下，不必進確認視窗。
        /// </summary>
        public UpdatePlan PrepareUpdate(string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            var plan = ScanPlan(sourceDir, destDir, progress);
            if (plan.變更.Count == 0)
            {
                throw new DomainException("沒有需要更新的檔案");
            }

            return plan;
        }

        /// <summary>
        /// 掃描一次產生更新計畫；沒有變更也照常回傳，由不經確認視窗的呼叫端（CLI）自行判斷。
        /// </summary>
        public UpdatePlan ScanPlan(string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            return _diff.GetPlan(RequireExisting(sourceDir, _terms.Source), RequireExisting(destDir, _terms.Dest), progress);
        }

        /// <summary>
        /// 來源只用來對應備份資料夾名稱，可以已被刪除；目標必須存在。
        /// </summary>
        public List<BackupFolder> GetBackupFolders(string sourceDir, string destDir)
        {
            return _sync.ListBackups(RequireEntered(sourceDir, _terms.Source), RequireExisting(destDir, _terms.Dest)).ToList();
        }

        /// <summary>
        /// 依確認過的計畫套用，不再重新掃描；確認期間資料夾可能被刪，故再檢查一次存在。
        /// </summary>
        public Task ApplyAsync(UpdatePlan plan, SyncMode mode, IProgress<SyncProgress>? progress = null)
        {
            var source = RequireExisting(plan.來源, _terms.Source);
            var dest = RequireExisting(plan.目標, _terms.Dest);
            return _sync.ApplyAsync(plan.變更, source, dest, mode, progress);
        }

        /// <summary>
        /// 一次還原一個備份；選取幾筆是畫面的事，由呼叫端決定要還原哪一個。
        /// </summary>
        public Task RollbackAsync(BackupFolder backup, string destDir, SyncMode mode, IProgress<SyncProgress>? progress = null)
        {
            RequireBackupExists(backup.完整路徑);
            return _sync.RollbackAsync(backup.完整路徑, RequireExisting(destDir, _terms.Dest), mode, progress);
        }

        public void DeleteBackups(IReadOnlyList<BackupFolder> selected)
        {
            if (selected.Count == 0)
            {
                throw new DomainException("選擇的備份紀錄不存在");
            }

            foreach (var folder in selected)
            {
                RequireBackupExists(folder.完整路徑);
            }

            foreach (var folder in selected)
            {
                _sync.DeleteBackup(folder.完整路徑);
            }
        }

        // 去掉結尾的 \，否則 Path.GetFileName 會取到空字串，備份資料夾名稱對不上。
        private static string RequireEntered(string path, string label)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new DomainException($"請選擇{label}");
            }

            return Path.TrimEndingDirectorySeparator(path.Trim());
        }

        // 每次執行都重新檢查，涵蓋選好路徑後資料夾才被刪除的情況。
        private string RequireExisting(string path, string label)
        {
            var result = RequireEntered(path, label);
            if (_directories.Exists(result) == false)
            {
                throw new DomainException($"找不到{label}：{result}");
            }

            return result;
        }

        private void RequireBackupExists(string backupDir)
        {
            if (_directories.Exists(backupDir) == false)
            {
                throw new DomainException($"備份紀錄已不存在：{Path.GetFileName(backupDir)}，請重新按「備份紀錄」");
            }
        }
    }
}
