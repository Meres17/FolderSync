namespace FolderSync.Tests.Infrastructure.Synchronizers
{
    /// <summary>
    /// 以 FileShare.None 開啟檔案模擬站台占用 dll，驗證 FileOperations 會等占用解除後完成。
    /// </summary>
    [Collection("FileSystem")]
    public class FileOperationsTests : IDisposable
    {
        private readonly string _root;

        public FileOperationsTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "FolderSyncFileOps_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [Fact]
        public async Task CopyAsync_目標檔案暫時被占用_釋放後完成複製()
        {
            // arrange
            var source = WriteFile("src.dll", "NEW");
            var dest = WriteFile("dst\\a.dll", "OLD");
            var sut = new FileOperations(new FileLockRetry(100, TimeSpan.FromMilliseconds(20)));
            var holder = Lock(dest);

            // act
            var copy = sut.CopyAsync(new[] { new CopyOperation(source, "a.dll") }, Path.Combine(_root, "dst"));
            await Task.Delay(200);
            holder.Dispose();
            await copy;

            // assert
            Assert.Equal("NEW", File.ReadAllText(dest));
        }

        [Fact]
        public async Task CopyAsync_目標檔案持續被占用_重試用完後拋出FileLockedException()
        {
            // arrange
            var source = WriteFile("src.dll", "NEW");
            var dest = WriteFile("dst\\a.dll", "OLD");
            var sut = new FileOperations(new FileLockRetry(3, TimeSpan.FromMilliseconds(10)));
            using var holder = Lock(dest);

            // act
            var ex = await Assert.ThrowsAsync<FileLockedException>(() => sut.CopyAsync(new[] { new CopyOperation(source, "a.dll") }, Path.Combine(_root, "dst")));

            // assert
            Assert.Equal(dest, ex.Path);
        }

        [Fact]
        public async Task CopyAsync_其他檔案已失敗_被占用的檔案不等滿重試()
        {
            // arrange：a.dll 一直被占用，重試上限約 5 秒；missing.dll 來源不存在，會立即失敗
            var source = WriteFile("src.dll", "NEW");
            var dest = WriteFile("dst\\a.dll", "OLD");
            var sut = new FileOperations(new FileLockRetry(100, TimeSpan.FromMilliseconds(50)));
            using var holder = Lock(dest);
            var operations = new[]
            {
                new CopyOperation(source, "a.dll"),
                new CopyOperation(Path.Combine(_root, "missing.dll"), "missing.dll"),
            };
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // act
            await Assert.ThrowsAsync<FileNotFoundException>(() => sut.CopyAsync(operations, Path.Combine(_root, "dst")));

            // assert
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"耗時 {watch.Elapsed.TotalSeconds:0.0} 秒，應在其他檔案失敗後立即停止");
        }

        [Fact]
        public async Task DeleteAsync_檔案暫時被占用_釋放後完成刪除()
        {
            // arrange
            var path = WriteFile("a.dll", "OLD");
            var sut = new FileOperations(new FileLockRetry(100, TimeSpan.FromMilliseconds(20)));
            var holder = Lock(path);

            // act
            var delete = sut.DeleteAsync(new[] { path });
            await Task.Delay(200);
            holder.Dispose();
            await delete;

            // assert
            Assert.False(File.Exists(path));
        }

        public void Dispose()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        private string WriteFile(string relativePath, string content)
        {
            var path = Path.Combine(_root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
            return path;
        }

        private static FileStream Lock(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        }
    }
}
