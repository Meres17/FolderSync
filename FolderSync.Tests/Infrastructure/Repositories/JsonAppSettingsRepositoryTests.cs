namespace FolderSync.Tests.Infrastructure.Repositories
{
    public class JsonAppSettingsRepositoryTests : IDisposable
    {
        private readonly string _path;

        public JsonAppSettingsRepositoryTests()
        {
            _path = Path.Combine(Path.GetTempPath(), "FolderSyncSettings_" + Guid.NewGuid().ToString("N") + ".json");
        }

        [Fact]
        public void SaveThenLoad_往返保留設定()
        {
            // Arrange
            var sut = new JsonAppSettingsRepository(_path);
            var settings = new AppSettings
            {
                Source = "C:\\src",
                Dest = "C:\\dst",
                IgnoreFiles = new[] { "a.txt" },
                IgnoreFolders = new[] { "logs" },
                SiteDelay = 1234,
            };

            // Act
            sut.Save(settings);
            var loaded = sut.Load();

            // Assert
            Assert.Equal("C:\\src", loaded.Source);
            Assert.Equal("C:\\dst", loaded.Dest);
            Assert.Equal(new[] { "a.txt" }, loaded.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, loaded.IgnoreFolders);
            Assert.Equal(1234, loaded.SiteDelay);
        }

        [Fact]
        public void Load_檔案不存在_回傳預設設定()
        {
            // Arrange
            var sut = new JsonAppSettingsRepository(_path);

            // Act
            var loaded = sut.Load();

            // Assert
            Assert.Equal("", loaded.Source);
        }

        [Fact]
        public void Load_內容毀損_拋出設定檔格式錯誤並指出路徑()
        {
            // arrange
            File.WriteAllText(_path, "{ not valid json");
            var sut = new JsonAppSettingsRepository(_path);

            // act
            var ex = Assert.Throws<DomainException>(() => sut.Load());

            // assert
            Assert.Contains("設定檔無法讀取或格式錯誤", ex.Message);
            Assert.Contains(_path, ex.Message);
        }

        [Fact]
        public void Load_內容為null_回傳預設設定()
        {
            // arrange
            File.WriteAllText(_path, "null");
            var sut = new JsonAppSettingsRepository(_path);

            // act
            var result = sut.Load();

            // assert
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
        }

        public void Dispose()
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }
    }
}
