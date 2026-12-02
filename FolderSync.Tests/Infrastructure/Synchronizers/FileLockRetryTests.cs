namespace FolderSync.Tests.Infrastructure.Synchronizers
{
    public class FileLockRetryTests
    {
        // Windows 的 ERROR_SHARING_VIOLATION（32）包成 HRESULT
        private const int SharingViolationHResult = unchecked((int)0x80070020);
        private const string FilePath = "dst\\a.dll";

        [Fact]
        public async Task RunAsync_檔案被占用_重試到成功為止()
        {
            // arrange
            var calls = 0;
            var sut = new FileLockRetry(5, TimeSpan.Zero);

            // act
            await sut.RunAsync(FilePath, () =>
            {
                calls++;
                if (calls < 3)
                {
                    throw new IOException("locked", SharingViolationHResult);
                }
            });

            // assert
            Assert.Equal(3, calls);
        }

        [Fact]
        public async Task RunAsync_持續被占用_用完次數後拋出FileLockedException()
        {
            // arrange
            var calls = 0;
            var sut = new FileLockRetry(4, TimeSpan.Zero);

            // act
            var ex = await Assert.ThrowsAsync<FileLockedException>(() => sut.RunAsync(FilePath, () =>
            {
                calls++;
                throw new IOException("locked", SharingViolationHResult);
            }).AsTask());

            // assert
            Assert.Equal(4, calls);
            Assert.Equal(FilePath, ex.Path);
            Assert.Contains(FilePath, ex.Message);
            Assert.Equal("locked", ex.InnerException?.Message);
        }

        [Fact]
        public async Task RunAsync_非占用的IO錯誤_不重試直接拋出()
        {
            // arrange
            var calls = 0;
            var sut = new FileLockRetry(5, TimeSpan.Zero);

            // act
            await Assert.ThrowsAsync<FileNotFoundException>(() => sut.RunAsync(FilePath, () =>
            {
                calls++;
                throw new FileNotFoundException("missing");
            }).AsTask());

            // assert
            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task RunAsync_等待重試時被取消_立即停止()
        {
            // arrange
            var calls = 0;
            var sut = new FileLockRetry(5, TimeSpan.FromMinutes(1));
            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            // act
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.RunAsync(FilePath, () =>
            {
                calls++;
                throw new IOException("locked", SharingViolationHResult);
            }, cts.Token).AsTask());

            // assert
            Assert.Equal(1, calls);
        }

        [Fact]
        public void 建構_嘗試次數小於1_拋出例外()
        {
            // act & assert
            Assert.Throws<ArgumentOutOfRangeException>(() => new FileLockRetry(0, TimeSpan.Zero));
        }
    }
}
