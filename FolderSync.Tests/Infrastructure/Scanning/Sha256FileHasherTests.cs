namespace FolderSync.Tests.Infrastructure.Scanning
{
    public class Sha256FileHasherTests
    {
        [Fact]
        public void Hash_已知內容_回傳標準SHA256十六進位()
        {
            // arrange
            var path = CreateTempFile("abc");
            var sut = new Sha256FileHasher();

            // act
            var result = sut.Hash(path);

            // assert
            Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", result);
        }

        [Fact]
        public void Hash_大小相同內容不同_雜湊不同()
        {
            // arrange
            var first = CreateTempFile("SRC-A");
            var second = CreateTempFile("DST-A");
            var sut = new Sha256FileHasher();

            // act
            var result = sut.Hash(first);

            // assert
            Assert.NotEqual(sut.Hash(second), result);
        }

        [Fact]
        public void Hash_檔案正被其他程式寫入開啟_仍可讀取()
        {
            // arrange
            var path = CreateTempFile("abc");
            using var writer = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            var sut = new Sha256FileHasher();

            // act
            var result = sut.Hash(path);

            // assert
            Assert.Equal(64, result.Length);
        }

        private static string CreateTempFile(string content)
        {
            var path = Path.Combine(Path.GetTempPath(), "FolderSyncHash_" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(path, content);
            return path;
        }
    }
}
