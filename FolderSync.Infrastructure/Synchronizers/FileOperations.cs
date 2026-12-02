namespace FolderSync.Infrastructure.Synchronizers
{
    /// <summary>
    /// 以實際檔案系統執行複製/刪除的 adapter；每個檔案並行處理，來源為 null 則略過。
    /// 檔案被占用（例如站台尚未釋放 dll）時等待後重試，見 <see cref="FileLockRetry"/>。
    /// </summary>
    public class FileOperations : IFileOperations
    {
        // 限制同時進行的檔案 IO 數，避免大量檔案時塞爆 thread pool 與磁碟爭用。
        private static readonly ParallelOptions Parallelism = new() { MaxDegreeOfParallelism = Environment.ProcessorCount };

        private readonly FileLockRetry _retry;

        public FileOperations()
            : this(FileLockRetry.Default)
        {
        }

        internal FileOperations(FileLockRetry retry)
        {
            _retry = retry ?? throw new ArgumentNullException(nameof(retry));
        }

        public Task CopyAsync(IEnumerable<CopyOperation> operations, string destinationRoot, Action? onFileDone = null)
        {
            // 任一檔案失敗時 ForEachAsync 會取消 token，其他還在等重試的檔案隨即停止。
            return Parallel.ForEachAsync(operations, Parallelism, async (op, token) =>
            {
                if (op.Source is not null)
                {
                    var destPath = Path.Combine(destinationRoot, op.RelativePath);
                    EnsureDirectory(Path.GetDirectoryName(destPath));
                    await _retry.RunAsync(destPath, () => File.Copy(op.Source, destPath, true), token);
                }
                onFileDone?.Invoke();
            });
        }

        public Task DeleteAsync(IEnumerable<string?> paths, Action? onFileDone = null)
        {
            return Parallel.ForEachAsync(paths, Parallelism, async (path, token) =>
            {
                if (path is not null)
                {
                    await _retry.RunAsync(path, () => File.Delete(path), token);
                }
                onFileDone?.Invoke();
            });
        }

        private static void EnsureDirectory(string? dir)
        {
            if (string.IsNullOrEmpty(dir) == false)
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
