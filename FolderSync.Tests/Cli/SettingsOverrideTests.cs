using FolderSyncCli.Commands;
using FolderSyncCli.Composition;
using NSubstitute;

namespace FolderSync.Tests.Cli
{
    public class SettingsOverrideTests
    {
        [Fact]
        public void ApplyTo_四項都指定_全部取代設定檔的值()
        {
            // arrange
            var sut = new SettingsOverride(new[] { "web.config" }, new[] { "logs", "temp" }, 0, 5);

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(new[] { "web.config" }, result.IgnoreFiles);
            Assert.Equal(new[] { "logs", "temp" }, result.IgnoreFolders);
            Assert.Equal(0, result.SiteDelay);
            Assert.Equal(5, result.RetentionCount);
        }

        [Fact]
        public void ApplyTo_只指定忽略資料夾_其餘沿用設定檔()
        {
            // arrange
            var sut = new SettingsOverride(null, new[] { "temp" }, null, null);

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(new[] { "appsettings*.json", "*.pdb" }, result.IgnoreFiles);
            Assert.Equal(new[] { "temp" }, result.IgnoreFolders);
            Assert.Equal(1234, result.SiteDelay);
            Assert.Equal(3, result.RetentionCount);
        }

        [Fact]
        public void ApplyTo_忽略檔名指定空清單_該項不忽略任何東西()
        {
            // arrange
            var sut = new SettingsOverride(Array.Empty<string>(), null, null, null);

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Empty(result.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
        }

        [Fact]
        public void ApplyTo_只指定站台等待與保留份數_忽略清單沿用設定檔()
        {
            // arrange
            var sut = new SettingsOverride(null, null, 8000, 0);

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(8000, result.SiteDelay);
            Assert.Equal(0, result.RetentionCount);
            Assert.Equal(new[] { "appsettings*.json", "*.pdb" }, result.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
        }

        [Fact]
        public void IsEmpty_四項都沒給_為true()
        {
            // arrange
            var sut = new SettingsOverride(null, null, null, null);

            // act
            var result = sut.IsEmpty;

            // assert
            Assert.True(result);
        }

        [Fact]
        public void IsEmpty_只給保留份數0_為false()
        {
            // arrange
            var sut = new SettingsOverride(null, null, null, 0);

            // act
            var result = sut.IsEmpty;

            // assert
            Assert.False(result);
        }

        [Fact]
        public void Load_包住設定檔倉儲_回傳套用命令列設定後的結果()
        {
            // arrange
            var stub = Substitute.For<IAppSettingsRepository>();
            stub.Load().Returns(CreateSettings());
            var sut = new OverrideSettingsRepository(stub, new SettingsOverride(new[] { "web.config" }, null, 500, null));

            // act
            var result = sut.Load();

            // assert
            Assert.Equal(new[] { "web.config" }, result.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
            Assert.Equal(500, result.SiteDelay);
            Assert.Equal(3, result.RetentionCount);
        }

        private static AppSettings CreateSettings()
        {
            return new AppSettings
            {
                IgnoreFiles = new[] { "appsettings*.json", "*.pdb" },
                IgnoreFolders = new[] { "logs" },
                SiteDelay = 1234,
                RetentionCount = 3,
            };
        }
    }
}
