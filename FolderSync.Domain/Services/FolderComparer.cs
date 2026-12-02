namespace FolderSync.Domain.Services
{
    /// <summary>
    /// 比對來源與目標的檔案快照，產出有差異的檔案狀態清單。
    /// 兩側都有的檔案以內容判斷：大小不同即視為不同，大小相同才比對雜湊。
    /// </summary>
    public class FolderComparer
    {
        // 雜湊主要卡在網路讀檔；實測 2000 檔／640 MB 的網路磁碟：4 條約 35 秒、8 條約 22 秒、16 條約 17 秒，取 8 兼顧伺服器負擔。
        private const int HashParallelism = 8;
        private readonly IFileHasher _hasher;

        public FolderComparer(IFileHasher hasher)
        {
            _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
        }

        /// <param name="onFileDone">每比對完一個檔案呼叫一次，供回報進度；可能從多個執行緒同時呼叫。</param>
        public List<FileStatus> Compare(
            IEnumerable<FileSnapshot> source,
            IEnumerable<FileSnapshot> dest,
            IgnorePolicy ignore,
            Action? onFileDone = null)
        {
            return Diff(source, dest, path => ignore.ShouldIgnore(path) == false, onFileDone);
        }

        /// <summary>
        /// 只比對符合忽略規則的檔案，產出「有差異但不會被同步」的清單。
        /// </summary>
        public List<FileStatus> CompareIgnored(
            IEnumerable<FileSnapshot> source,
            IEnumerable<FileSnapshot> dest,
            IgnorePolicy ignore,
            Action? onFileDone = null)
        {
            return Diff(source, dest, ignore.ShouldIgnore, onFileDone);
        }

        private List<FileStatus> Diff(
            IEnumerable<FileSnapshot> source,
            IEnumerable<FileSnapshot> dest,
            Func<string, bool> include,
            Action? onFileDone)
        {
            var sourceMap = ToMap(source, include);
            var destMap = ToMap(dest, include);

            var pairs = new List<(string Path, FileSnapshot? Source, FileSnapshot? Dest)>();
            foreach (var (relativePath, sourceFile) in sourceMap)
            {
                destMap.Remove(relativePath, out var destFile);
                pairs.Add((relativePath, sourceFile, destFile));
            }

            // 剩餘的 destMap 即為僅存在於目標的檔案
            foreach (var (relativePath, destFile) in destMap)
            {
                pairs.Add((relativePath, null, destFile));
            }

            return pairs
                .AsParallel()
                .WithDegreeOfParallelism(HashParallelism)
                .Select(x => CreateFileStatus(x.Path, x.Source, x.Dest, onFileDone))
                .Where(x => x.狀態 != CompareState.內容相同)
                .OrderBy(x => x.狀態)
                .ThenBy(x => x.相對路徑)
                .ToList();
        }

        // Windows 檔案系統不分大小寫：路徑只差大小寫（如 SVG\a.svg 與 svg\a.svg）視為同一個檔案，
        // 否則會同時判定為新增與刪除，複製與刪除打到同一個實體檔案。
        private static Dictionary<string, FileSnapshot> ToMap(IEnumerable<FileSnapshot> snapshots, Func<string, bool> include)
        {
            return snapshots
                .Where(x => include(x.相對路徑))
                .ToDictionary(x => x.相對路徑, StringComparer.OrdinalIgnoreCase);
        }

        private FileStatus CreateFileStatus(string relativePath, FileSnapshot? source, FileSnapshot? dest, Action? onFileDone)
        {
            var result = new FileStatus(
                relativePath,
                source?.完整路徑, source?.最後修改時間,
                dest?.完整路徑, dest?.最後修改時間,
                SameContent(source, dest));
            onFileDone?.Invoke();
            return result;
        }

        private bool SameContent(FileSnapshot? source, FileSnapshot? dest)
        {
            if (source == null || dest == null)
                return false;

            if (source.大小 != dest.大小)
                return false;

            return _hasher.Hash(source.完整路徑) == _hasher.Hash(dest.完整路徑);
        }
    }
}
