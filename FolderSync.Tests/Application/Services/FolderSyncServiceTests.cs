
using NSubstitute;

namespace FolderSync.Tests.Application.Services
{
    public class FolderSyncServiceTests
    {
        private const string Src = "src";
        private const string Dst = "dst";

        [Fact]
        public void GetSyncModes_委派給Factory()
        {
            // Arrange
            var (sut, _, factory, _) = NewService();
            factory.Modes.Returns(new[] { SyncMode.資料夾, SyncMode.站台 });

            // Act & Assert
            Assert.Equal(new[] { SyncMode.資料夾, SyncMode.站台 }, sut.GetSyncModes());
        }

        [Theory]
        [InlineData(Src, true)]
        [InlineData(" src\\ ", true)]
        [InlineData("missing", false)]
        public void FolderExists_去掉前後空白與結尾斜線後查詢(string path, bool expected)
        {
            // Arrange
            var (sut, _, _, _) = NewService(ExistOnly(Src));

            // Act & Assert
            Assert.Equal(expected, sut.FolderExists(path));
        }

        [Fact]
        public void GetDiffFiles_掃描來源與目標後比對產生差異()
        {
            // Arrange
            var (sut, scanner, _, _) = NewService();
            scanner.Scan(Src).Returns(new[] { Snap("a.txt") });
            scanner.Scan(Dst).Returns(Array.Empty<FileSnapshot>());

            // Act
            var diff = sut.GetDiffFiles(Src, Dst);

            // Assert
            Assert.Single(diff);
            Assert.Equal(CompareState.新增檔案, diff[0].狀態);
        }

        [Fact]
        public async Task ApplyAsync_依計畫呼叫Synchronizer的ApplyAsync()
        {
            // arrange
            var (sut, _, factory, _) = NewService();
            var sync = Substitute.For<IFolderSynchronizer>();
            factory.Create(SyncMode.資料夾).Returns(sync);
            var plan = CreatePlan(new List<FileStatus> { new("a.txt", "full\\a.txt", new DateTime(2023, 1, 1), null, null, sameContent: false) });
            var progress = Substitute.For<IProgress<SyncProgress>>();

            // act
            await sut.ApplyAsync(plan, SyncMode.資料夾, progress);

            // assert
            await sync.Received(1).ApplyAsync(plan.變更, Src, Dst, progress);
        }

        [Fact]
        public void PrepareUpdate_掃描一次_同時產出變更與略過清單()
        {
            // arrange
            var (sut, scanner, _, _) = NewService();
            scanner.Scan(Src).Returns(new[] { Snap("a.txt"), Snap("appsettings.json") });
            scanner.Scan(Dst).Returns(Array.Empty<FileSnapshot>());

            // act
            var result = sut.PrepareUpdate(Src, Dst);

            // assert
            Assert.Equal("a.txt", Assert.Single(result.變更).檔名);
            Assert.Equal("appsettings.json", Assert.Single(result.略過).檔名);
            scanner.Received(1).Scan(Src);
            scanner.Received(1).Scan(Dst);
        }

        [Fact]
        public void PrepareUpdate_沒有變更_拋出沒有需要更新的檔案()
        {
            // arrange
            var (sut, scanner, _, _) = NewService();
            scanner.Scan(Src).Returns(new[] { Snap("appsettings.json") });
            scanner.Scan(Dst).Returns(Array.Empty<FileSnapshot>());

            // act
            var ex = Assert.Throws<DomainException>(() => sut.PrepareUpdate(Src, Dst));

            // assert
            Assert.Equal("沒有需要更新的檔案", ex.Message);
        }

        [Fact]
        public async Task RollbackAsync_選取一筆_呼叫Synchronizer的RollbackAsync()
        {
            // Arrange
            var (sut, _, factory, _) = NewService();
            var sync = Substitute.For<IFolderSynchronizer>();
            factory.Create(SyncMode.站台).Returns(sync);
            var backup = new BackupFolder("C:\\backup\\20230101_1200");

            // Act
            await sut.RollbackAsync(backup, Dst, SyncMode.站台);

            // Assert
            await sync.Received(1).RollbackAsync("C:\\backup\\20230101_1200", Dst);
        }

        [Fact]
        public void DeleteBackups_逐筆刪除()
        {
            // Arrange
            var (sut, _, _, backups) = NewService();
            var selected = new List<BackupFolder> { new("a"), new("b") };

            // Act
            sut.DeleteBackups(selected);

            // Assert
            backups.Received(1).DeleteBackup("a");
            backups.Received(1).DeleteBackup("b");
        }

        [Fact]
        public void DeleteBackups_沒有選取_拋出DomainException()
        {
            // Arrange
            var (sut, _, _, _) = NewService();

            // Act & Assert
            Assert.Throws<DomainException>(() => sut.DeleteBackups(new List<BackupFolder>()));
        }

        [Fact]
        public void GetBackupFolders_委派給Backups()
        {
            // Arrange
            var (sut, _, _, backups) = NewService();
            backups.ListBackups(Src, Dst).Returns(new List<BackupFolder> { new("a") });

            // Act & Assert
            Assert.Single(sut.GetBackupFolders(Src, Dst));
        }

        [Fact]
        public void GetDiffFiles_來源空白_拋出請選擇來源資料夾()
        {
            // arrange
            var (sut, _, _, _) = NewService();

            // act
            var ex = Assert.Throws<DomainException>(() => sut.GetDiffFiles(" ", Dst));

            // assert
            Assert.Equal("請選擇來源資料夾", ex.Message);
        }

        [Fact]
        public void GetDiffFiles_目標已被刪除_拋出找不到目標資料夾()
        {
            // arrange
            var (sut, _, _, _) = NewService(ExistOnly(Src));

            // act
            var ex = Assert.Throws<DomainException>(() => sut.GetDiffFiles(Src, Dst));

            // assert
            Assert.Equal("找不到目標資料夾：dst", ex.Message);
        }

        [Fact]
        public void GetDiffFiles_路徑結尾有反斜線_去除後再掃描()
        {
            // arrange
            var (sut, scanner, _, _) = NewService();
            scanner.Scan(Src).Returns(new[] { Snap("a.txt") });
            scanner.Scan(Dst).Returns(Array.Empty<FileSnapshot>());

            // act
            var result = sut.GetDiffFiles(Src + "\\", Dst + "\\");

            // assert
            Assert.Single(result);
        }

        [Fact]
        public void PrepareUpdate_來源已被刪除_拋出找不到來源資料夾()
        {
            // arrange
            var (sut, _, _, _) = NewService(ExistOnly(Dst));

            // act
            var ex = Assert.Throws<DomainException>(() => sut.PrepareUpdate(Src, Dst));

            // assert
            Assert.Equal("找不到來源資料夾：src", ex.Message);
        }

        [Fact]
        public async Task ApplyAsync_確認期間目標被刪除_不呼叫Synchronizer()
        {
            // arrange
            var (sut, _, factory, _) = NewService(ExistOnly(Src));
            var plan = CreatePlan(new List<FileStatus>());

            // act
            var ex = await Assert.ThrowsAsync<DomainException>(() => sut.ApplyAsync(plan, SyncMode.資料夾));

            // assert
            Assert.Equal("找不到目標資料夾：dst", ex.Message);
            factory.DidNotReceive().Create(Arg.Any<SyncMode>());
        }

        [Fact]
        public void GetBackupFolders_來源已被刪除_仍列出備份()
        {
            // arrange
            var (sut, _, _, backups) = NewService(ExistOnly(Dst));
            backups.ListBackups(Src, Dst).Returns(new List<BackupFolder> { new("a") });

            // act
            var result = sut.GetBackupFolders(Src, Dst);

            // assert
            Assert.Single(result);
        }

        [Fact]
        public void GetBackupFolders_來源空白_拋出請選擇來源資料夾()
        {
            // arrange
            var (sut, _, _, backups) = NewService();

            // act
            var ex = Assert.Throws<DomainException>(() => sut.GetBackupFolders("", Dst));

            // assert
            Assert.Equal("請選擇來源資料夾", ex.Message);
            backups.DidNotReceive().ListBackups(Arg.Any<string>(), Arg.Any<string>());
        }

        [Fact]
        public async Task RollbackAsync_備份已被刪除_不呼叫Synchronizer()
        {
            // arrange
            var (sut, _, factory, _) = NewService(ExistOnly(Dst));
            var backup = new BackupFolder("C:\\backup\\20230101_1200");

            // act
            var ex = await Assert.ThrowsAsync<DomainException>(() => sut.RollbackAsync(backup, Dst, SyncMode.資料夾));

            // assert
            Assert.Equal("備份紀錄已不存在：20230101_1200，請重新按「備份紀錄」", ex.Message);
            factory.DidNotReceive().Create(Arg.Any<SyncMode>());
        }

        [Fact]
        public async Task RollbackAsync_目標已被刪除_不呼叫Synchronizer()
        {
            // arrange
            var (sut, _, factory, _) = NewService(ExistOnly("C:\\backup\\20230101_1200"));
            var backup = new BackupFolder("C:\\backup\\20230101_1200");

            // act
            var ex = await Assert.ThrowsAsync<DomainException>(() => sut.RollbackAsync(backup, Dst, SyncMode.資料夾));

            // assert
            Assert.Equal("找不到目標資料夾：dst", ex.Message);
            factory.DidNotReceive().Create(Arg.Any<SyncMode>());
        }

        [Fact]
        public void DeleteBackups_其中一筆已被刪除_全部不刪除()
        {
            // arrange
            var (sut, _, _, backups) = NewService(ExistOnly("a"));
            var selected = new List<BackupFolder> { new("a"), new("b") };

            // act
            var ex = Assert.Throws<DomainException>(() => sut.DeleteBackups(selected));

            // assert
            Assert.Equal("備份紀錄已不存在：b，請重新按「備份紀錄」", ex.Message);
            backups.DidNotReceive().DeleteBackup(Arg.Any<string>());
        }

        private static FileSnapshot Snap(string relativePath)
        {
            return new FileSnapshot(relativePath, "full\\" + relativePath, new DateTime(2023, 1, 1), 0);
        }

        [Fact]
        public void GetDiffFiles_注入用語_錯誤訊息用注入的資料夾稱呼()
        {
            // arrange
            var terms = new FolderTerms("新版資料夾", "現行資料夾", "提示");
            var (sut, _, _, _) = NewService(ExistOnly(Src), terms);

            // act
            var missing = Assert.Throws<DomainException>(() => sut.GetDiffFiles(Src, Dst));
            var blank = Assert.Throws<DomainException>(() => sut.GetDiffFiles("", Dst));

            // assert
            Assert.Equal("找不到現行資料夾：dst", missing.Message);
            Assert.Equal("請選擇新版資料夾", blank.Message);
        }

        private static (FolderSyncService, IFolderScanner, IFolderSynchronizerFactory, IBackupRepository) NewService(IDirectoryProbe? directories = null, FolderTerms? terms = null)
        {
            var scanner = Substitute.For<IFolderScanner>();
            var factory = Substitute.For<IFolderSynchronizerFactory>();
            var backups = Substitute.For<IBackupRepository>();
            var repo = Substitute.For<IAppSettingsRepository>();
            repo.Load().Returns(new AppSettings());
            var diff = new FolderDiffService(scanner, new FolderComparer(Substitute.For<IFileHasher>()), new AppSettingsProvider(repo));
            var sync = new AuditedSyncExecutor(factory, backups, Substitute.For<IAuditLog>());
            var sut = new FolderSyncService(diff, sync, directories ?? AllExist(), terms);
            return (sut, scanner, factory, backups);
        }

        private static UpdatePlan CreatePlan(IReadOnlyList<FileStatus> changes)
        {
            return new UpdatePlan(Src, Dst, changes, new List<FileStatus>());
        }

        private static IDirectoryProbe AllExist()
        {
            var stub = Substitute.For<IDirectoryProbe>();
            stub.Exists(Arg.Any<string>()).Returns(true);
            return stub;
        }

        private static IDirectoryProbe ExistOnly(string path)
        {
            var stub = Substitute.For<IDirectoryProbe>();
            stub.Exists(path).Returns(true);
            return stub;
        }
    }
}
