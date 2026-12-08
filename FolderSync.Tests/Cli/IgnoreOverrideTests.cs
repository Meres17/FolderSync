using FolderSyncCli.Commands;
using FolderSyncCli.Composition;
using NSubstitute;

namespace FolderSync.Tests.Cli
{
    public class IgnoreOverrideTests
    {
        [Fact]
        public void ApplyTo_兩項都指定_整個取代設定檔的清單()
        {
            // arrange
            var sut = new IgnoreOverride(new[] { "web.config" }, new[] { "logs", "temp" });

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(new[] { "web.config" }, result.IgnoreFiles);
            Assert.Equal(new[] { "logs", "temp" }, result.IgnoreFolders);
        }

        [Fact]
        public void ApplyTo_只指定資料夾_檔名清單沿用設定檔()
        {
            // arrange
            var sut = new IgnoreOverride(null, new[] { "temp" });

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(new[] { "appsettings*.json", "*.pdb" }, result.IgnoreFiles);
            Assert.Equal(new[] { "temp" }, result.IgnoreFolders);
        }

        [Fact]
        public void ApplyTo_指定空清單_該項不忽略任何東西()
        {
            // arrange
            var sut = new IgnoreOverride(Array.Empty<string>(), null);

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Empty(result.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
        }

        [Fact]
        public void ApplyTo_忽略以外的設定_維持設定檔的值()
        {
            // arrange
            var sut = new IgnoreOverride(new[] { "a.txt" }, new[] { "b" });

            // act
            var result = sut.ApplyTo(CreateSettings());

            // assert
            Assert.Equal(1234, result.SiteDelay);
            Assert.Equal(3, result.RetentionCount);
        }

        [Fact]
        public void Load_包住設定檔倉儲_回傳套用命令列忽略清單後的設定()
        {
            // arrange
            var stub = Substitute.For<IAppSettingsRepository>();
            stub.Load().Returns(CreateSettings());
            var sut = new IgnoreOverrideSettingsRepository(stub, new IgnoreOverride(new[] { "web.config" }, null));

            // act
            var result = sut.Load();

            // assert
            Assert.Equal(new[] { "web.config" }, result.IgnoreFiles);
            Assert.Equal(new[] { "logs" }, result.IgnoreFolders);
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
