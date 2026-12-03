
using NSubstitute;

namespace FolderSync.Tests.Application.Services
{
    public class AuditedSyncExecutorTests
    {
        private const string Src = "src";
        private const string Dst = "dst";

        [Fact]
        public void Modes_委派給Factory()
        {
            // Arrange
            var (sut, factory, _) = New();
            factory.Modes.Returns(new[] { SyncMode.資料夾 });

            // Act & Assert
            Assert.Equal(new[] { SyncMode.資料夾 }, sut.Modes);
        }

        [Fact]
        public async Task ApplyAsync_依模式建立Synchronizer並套用()
        {
            // Arrange
            var (sut, factory, _) = New();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            factory.Create(SyncMode.資料夾).Returns(synchronizer);
            var changes = new List<FileStatus>();

            // Act
            await sut.ApplyAsync(changes, Src, Dst, SyncMode.資料夾);

            // Assert
            await synchronizer.Received(1).ApplyAsync(changes, Src, Dst);
        }

        [Fact]
        public async Task RollbackAsync_依模式建立Synchronizer並還原()
        {
            // Arrange
            var (sut, factory, _) = New();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            factory.Create(SyncMode.站台).Returns(synchronizer);

            // Act
            await sut.RollbackAsync("backupDir", Dst, SyncMode.站台);

            // Assert
            await synchronizer.Received(1).RollbackAsync("backupDir", Dst);
        }

        [Fact]
        public void ListBackups_委派給Backups()
        {
            // Arrange
            var (sut, _, backups) = New();
            backups.ListBackups(Src, Dst).Returns(new List<BackupFolder> { new("a") });

            // Act & Assert
            Assert.Single(sut.ListBackups(Src, Dst));
        }

        [Fact]
        public void DeleteBackup_委派給Backups()
        {
            // Arrange
            var (sut, _, backups) = New();

            // Act
            sut.DeleteBackup("a");

            // Assert
            backups.Received(1).DeleteBackup("a");
        }

        [Fact]
        public async Task ApplyAsync_失敗_記錄錯誤並重拋()
        {
            // Arrange
            var factory = Substitute.For<IFolderSynchronizerFactory>();
            var backups = Substitute.For<IBackupRepository>();
            var log = Substitute.For<IAuditLog>();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            synchronizer.ApplyAsync(Arg.Any<IReadOnlyList<FileStatus>>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException(new IOException("磁碟錯誤")));
            factory.Create(SyncMode.資料夾).Returns(synchronizer);
            var sut = new AuditedSyncExecutor(factory, backups, log);

            // Act & Assert
            await Assert.ThrowsAsync<IOException>(
                () => sut.ApplyAsync(new List<FileStatus>(), Src, Dst, SyncMode.資料夾));
            log.Received(1).Error(Arg.Any<string>(), Arg.Any<IOException>());
        }

        [Fact]
        public async Task ApplyAsync_資料夾模式檔案被占用_訊息提示改用站台模式()
        {
            // Arrange
            var (sut, factory, _) = New();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            synchronizer.ApplyAsync(Arg.Any<IReadOnlyList<FileStatus>>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException(new FileLockedException("dst\\a.dll")));
            factory.Create(SyncMode.資料夾).Returns(synchronizer);

            // Act
            var ex = await Assert.ThrowsAsync<FileLockedException>(
                () => sut.ApplyAsync(new List<FileStatus>(), Src, Dst, SyncMode.資料夾));

            // Assert
            Assert.Contains("dst\\a.dll", ex.Message);
            Assert.Contains("請改用站台模式", ex.Message);
        }

        [Fact]
        public async Task RollbackAsync_資料夾模式檔案被占用_訊息提示改用站台模式()
        {
            // Arrange
            var (sut, factory, _) = New();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            synchronizer.RollbackAsync(Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException(new FileLockedException("dst\\a.dll")));
            factory.Create(SyncMode.資料夾).Returns(synchronizer);

            // Act
            var ex = await Assert.ThrowsAsync<FileLockedException>(
                () => sut.RollbackAsync("backupDir", Dst, SyncMode.資料夾));

            // Assert
            Assert.Contains("請改用站台模式", ex.Message);
        }

        [Fact]
        public async Task ApplyAsync_站台模式檔案被占用_不加改用站台模式提示()
        {
            // Arrange
            var (sut, factory, _) = New();
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            synchronizer.ApplyAsync(Arg.Any<IReadOnlyList<FileStatus>>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException(new FileLockedException("dst\\a.dll")));
            factory.Create(SyncMode.站台).Returns(synchronizer);

            // Act
            var ex = await Assert.ThrowsAsync<FileLockedException>(
                () => sut.ApplyAsync(new List<FileStatus>(), Src, Dst, SyncMode.站台));

            // Assert
            Assert.Contains("dst\\a.dll", ex.Message);
            Assert.DoesNotContain("請改用站台模式", ex.Message);
        }

        [Fact]
        public async Task ApplyAsync_注入用語_資料夾模式被占用時用注入的提示()
        {
            // Arrange
            var (sut, factory, _) = New(new FolderTerms("新版資料夾", "現行資料夾", "自訂提示"));
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            synchronizer.ApplyAsync(Arg.Any<IReadOnlyList<FileStatus>>(), Arg.Any<string>(), Arg.Any<string>())
                .Returns(Task.FromException(new FileLockedException("dst\\a.dll")));
            factory.Create(SyncMode.資料夾).Returns(synchronizer);

            // Act
            var ex = await Assert.ThrowsAsync<FileLockedException>(
                () => sut.ApplyAsync(new List<FileStatus>(), Src, Dst, SyncMode.資料夾));

            // Assert
            Assert.Contains("自訂提示", ex.Message);
            Assert.DoesNotContain("請改用站台模式", ex.Message);
        }

        private static (AuditedSyncExecutor, IFolderSynchronizerFactory, IBackupRepository) New(FolderTerms? terms = null)
        {
            var factory = Substitute.For<IFolderSynchronizerFactory>();
            var backups = Substitute.For<IBackupRepository>();
            var sut = new AuditedSyncExecutor(factory, backups, Substitute.For<IAuditLog>(), terms);
            return (sut, factory, backups);
        }
    }
}
