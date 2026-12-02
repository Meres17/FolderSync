namespace FolderSync.Domain.Services
{
    /// <summary>
    /// 掃描來源與目標資料夾並比對，產出差異清單的領域服務。
    /// </summary>
    public class FolderDiffService
    {
        private readonly IFolderScanner _scanner;
        private readonly FolderComparer _comparer;
        private readonly AppSettingsProvider _settings;

        public FolderDiffService(IFolderScanner scanner, FolderComparer comparer, AppSettingsProvider settings)
        {
            _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
            _comparer = comparer ?? throw new ArgumentNullException(nameof(comparer));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public List<FileStatus> GetDiff(string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            var (source, dest) = Scan(sourceDir, destDir, progress);
            var counter = CompareCounter(source, dest, progress);
            return _comparer.Compare(source, dest, IgnorePolicy.From(_settings.Current), counter.Increment);
        }

        /// <summary>
        /// 只掃描一次，同時產出要同步的變更與因忽略規則而略過的差異；兩者共用同一個比對進度。
        /// </summary>
        public UpdatePlan GetPlan(string sourceDir, string destDir, IProgress<SyncProgress>? progress = null)
        {
            var (source, dest) = Scan(sourceDir, destDir, progress);
            var counter = CompareCounter(source, dest, progress);
            var ignore = IgnorePolicy.From(_settings.Current);
            return new UpdatePlan(
                sourceDir,
                destDir,
                _comparer.Compare(source, dest, ignore, counter.Increment),
                _comparer.CompareIgnored(source, dest, ignore, counter.Increment));
        }

        private (IReadOnlyList<FileSnapshot> Source, IReadOnlyList<FileSnapshot> Dest) Scan(string sourceDir, string destDir, IProgress<SyncProgress>? progress)
        {
            progress?.Report(new SyncProgress("掃描中…", 0, 0));
            return (_scanner.Scan(sourceDir), _scanner.Scan(destDir));
        }

        // 總數＝兩側相對路徑的聯集，即比對時會逐一處理的檔案數（含符合忽略規則者）；與 FolderComparer 一樣不分大小寫。
        private static ProgressCounter CompareCounter(IReadOnlyList<FileSnapshot> source, IReadOnlyList<FileSnapshot> dest, IProgress<SyncProgress>? progress)
        {
            var total = source.Select(x => x.相對路徑).Union(dest.Select(x => x.相對路徑), StringComparer.OrdinalIgnoreCase).Count();
            return new ProgressCounter("比對", total, progress);
        }
    }
}
