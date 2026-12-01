using FolderSync.Infrastructure;

namespace FolderSync.Tests.Infrastructure
{
    public class AppPathsTests
    {
        [Fact]
        public void BaseDirectory_為執行檔所在資料夾_不受工作目錄影響()
        {
            // act
            var result = AppPaths.BaseDirectory;

            // assert
            Assert.Equal(AppContext.BaseDirectory, result);
        }

        [Fact]
        public void 各檔案路徑_位於執行檔所在資料夾且檔名與現行交付一致()
        {
            // arrange
            var root = AppContext.BaseDirectory;

            // act
            var result = new[] { AppPaths.SettingsFile, AppPaths.LogFile, AppPaths.EnvironmentFile, AppPaths.OfflinePageTemplate, AppPaths.BackupRoot };

            // assert：已安裝電腦上的既有設定、log、備份都在這些位置，改名會讀不到舊資料
            Assert.Equal(new[]
            {
                Path.Combine(root, "appsettings.json"),
                Path.Combine(root, "logs", "foldersync.log"),
                Path.Combine(root, "environment.txt"),
                Path.Combine(root, "App_offline.htm"),
                Path.Combine(root, "Backup"),
            }, result);
        }
    }
}
