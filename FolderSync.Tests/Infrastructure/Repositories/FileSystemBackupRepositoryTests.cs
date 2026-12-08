using NSubstitute;

namespace FolderSync.Tests.Infrastructure.Repositories
{
    /// <summary>
    /// 備份根目錄指定為測試專用資料夾以隔離；同類別測試循序執行。
    /// </summary>
    [Collection("FileSystem")]
    public class FileSystemBackupRepositoryTests : IDisposable
    {
        private readonly string _root;
        private readonly string _source;
        private readonly string _dest;

        public FileSystemBackupRepositoryTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "FolderSyncBackup_" + Guid.NewGuid().ToString("N"));
            _source = Path.Combine(_root, "src");
            _dest = Path.Combine(_root, "dst");
            Directory.CreateDirectory(_root);
        }

        [Fact]
        public void ListBackups_只回傳時間戳命名的資料夾()
        {
            // Arrange
            var sut = NewRepository();
            var backupRoot = Path.Combine(_root, "Backup", "src_dst");
            Directory.CreateDirectory(Path.Combine(backupRoot, "20230101_120000"));
            Directory.CreateDirectory(Path.Combine(backupRoot, "not-a-timestamp"));

            // Act
            var backups = sut.ListBackups(_source, _dest);

            // Assert
            Assert.Single(backups);
            Assert.Equal("20230101_120000", backups[0].備份名稱);
        }

        [Fact]
        public void ListBackups_多筆備份_由新到舊排序()
        {
            // arrange：畫面預設選第一列，第一列必須是最新的
            var sut = NewRepository();
            var backupRoot = Path.Combine(_root, "Backup", "src_dst");
            Directory.CreateDirectory(Path.Combine(backupRoot, "20230102_120000"));
            Directory.CreateDirectory(Path.Combine(backupRoot, "20230103_080000"));
            Directory.CreateDirectory(Path.Combine(backupRoot, "20230101_235959"));

            // act
            var result = sut.ListBackups(_source, _dest);

            // assert
            Assert.Equal(new[] { "20230103_080000", "20230102_120000", "20230101_235959" }, result.Select(x => x.備份名稱));
        }

        [Fact]
        public void ReadBackup_分類資料夾不存在_回傳空清單()
        {
            // Arrange
            var sut = NewRepository();

            // Act
            var result = sut.ReadBackup(Path.Combine(_root, "nonexistent"), BackupCategory.Delete);

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public void CreateBackupDirectory_位於來源_目標的備份根目錄下()
        {
            // Arrange
            var sut = NewRepository();

            // Act
            var dir = sut.CreateBackupDirectory(_source, _dest);

            // Assert
            Assert.StartsWith(Path.Combine(_root, "Backup", "src_dst"), dir);
        }

        [Fact]
        public void CreateBackupDirectory_指定備份分組_位於分組名稱的資料夾下()
        {
            // arrange
            var sut = NewRepository(group: new BackupGroup("cpcimo"));

            // act
            var result = sut.CreateBackupDirectory(_source, _dest);

            // assert
            Assert.Equal(Path.Combine(_root, "Backup", "cpcimo"), Path.GetDirectoryName(result));
        }

        [Fact]
        public void ListBackups_指定備份分組_來源資料夾名稱不同仍列出同一組備份()
        {
            // arrange：來源名稱每次不同（例如組建編號），備份仍要找得到
            var sut = NewRepository(group: new BackupGroup("cpcimo"));
            Directory.CreateDirectory(Path.Combine(_root, "Backup", "cpcimo", "20230101_120000"));

            // act
            var result = sut.ListBackups(Path.Combine(_root, "20261208.2"), _dest);

            // assert
            Assert.Equal(new[] { "20230101_120000" }, result.Select(x => x.備份名稱));
        }

        [Fact]
        public void CreateBackupDirectory_指定備份分組且超過保留數_清理同組最舊備份()
        {
            // arrange
            var sut = NewRepository(retention: 2, group: new BackupGroup("cpcimo"));
            var groupRoot = Path.Combine(_root, "Backup", "cpcimo");
            Directory.CreateDirectory(Path.Combine(groupRoot, "20230101_120000"));
            Directory.CreateDirectory(Path.Combine(groupRoot, "20230102_120000"));

            // act
            sut.CreateBackupDirectory(Path.Combine(_root, "20261208.3"), _dest);

            // assert：保留最新 retention-1 = 1 個（加上即將建立的新備份共 2）
            var result = sut.ListBackups(_source, _dest).Select(x => x.備份名稱);
            Assert.Equal(new[] { "20230102_120000" }, result);
        }

        [Fact]
        public void CreateBackupDirectory_超過保留數_清理最舊備份()
        {
            // Arrange
            var sut = NewRepository(retention: 3);
            var backupRoot = Path.Combine(_root, "Backup", "src_dst");
            foreach (var name in new[] { "20230101_120000", "20230102_120000", "20230103_120000", "20230104_120000", "20230105_120000" })
            {
                Directory.CreateDirectory(Path.Combine(backupRoot, name));
            }

            // Act
            sut.CreateBackupDirectory(_source, _dest);

            // Assert：保留最新 retention-1 = 2 個（加上即將建立的新備份共 3）
            var remaining = sut.ListBackups(_source, _dest).Select(x => x.備份名稱).OrderBy(x => x).ToList();
            Assert.Equal(new[] { "20230104_120000", "20230105_120000" }, remaining);
        }

        private FileSystemBackupRepository NewRepository(int retention = 10, BackupGroup? group = null)
        {
            var repo = Substitute.For<IAppSettingsRepository>();
            repo.Load().Returns(new AppSettings { RetentionCount = retention });
            return new FileSystemBackupRepository(new FolderScanner(), new AppSettingsProvider(repo), TimeProvider.System, Path.Combine(_root, "Backup"), group);
        }

        public void Dispose()
        {
            try
            {
                Directory.Delete(_root, true);
            }
            catch
            {
                // 清理失敗不影響測試結果
            }
        }
    }
}
