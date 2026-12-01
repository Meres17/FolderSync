using FolderSyncCli.Commands;
using NSubstitute;

namespace FolderSync.Tests.Cli
{
    public class CliRunnerTests
    {
        private const string Src = @"C:\deploy\src";
        private const string Dst = @"C:\deploy\dst";

        [Fact]
        public async Task RunAsync_plan_列出差異且不呼叫同步_回傳0()
        {
            // arrange
            var (scanner, mock, _) = CreateDoubles();
            SeedScan(scanner, new[] { Snap(Src, "a.txt") }, Array.Empty<FileSnapshot>());
            var output = new StringWriter();
            var sut = CreateRunner(scanner, mock, Substitute.For<IBackupRepository>(), output);

            // act
            var result = await sut.RunAsync(Options(CliCommand.Plan));

            // assert
            Assert.Equal(ExitCode.Success, result);
            Assert.Contains("[新增檔案] a.txt", output.ToString());
            mock.DidNotReceiveWithAnyArgs().Create(default);
        }

        [Fact]
        public async Task RunAsync_apply沒有差異_不呼叫同步_回傳0()
        {
            // arrange
            var (scanner, mock, _) = CreateDoubles();
            SeedScan(scanner, Array.Empty<FileSnapshot>(), Array.Empty<FileSnapshot>());
            var output = new StringWriter();
            var sut = CreateRunner(scanner, mock, Substitute.For<IBackupRepository>(), output);

            // act
            var result = await sut.RunAsync(Options(CliCommand.Apply));

            // assert
            Assert.Equal(ExitCode.Success, result);
            Assert.Contains("沒有需要更新的檔案", output.ToString());
            mock.DidNotReceiveWithAnyArgs().Create(default);
        }

        [Fact]
        public async Task RunAsync_apply加NoDelete_只套用新增不套用刪除()
        {
            // arrange
            var (scanner, factory, mock) = CreateDoubles();
            SeedScan(scanner, new[] { Snap(Src, "add.txt") }, new[] { Snap(Dst, "del.txt") });
            var sut = CreateRunner(scanner, factory, Substitute.For<IBackupRepository>(), new StringWriter());

            // act
            var result = await sut.RunAsync(Options(CliCommand.Apply) with { NoDelete = true });

            // assert
            Assert.Equal(ExitCode.Success, result);
            await mock.Received(1).ApplyAsync(
                Arg.Is<IReadOnlyList<FileStatus>>(x => x.Single().相對路徑 == "add.txt"), Src, Dst, Arg.Any<IProgress<SyncProgress>?>());
        }

        [Fact]
        public async Task RunAsync_rollback預設latest_還原名稱最新的備份()
        {
            // arrange
            var (scanner, factory, mock) = CreateDoubles();
            var stub = Substitute.For<IBackupRepository>();
            stub.ListBackups(Src, Dst).Returns(new[] { Backup("20261130_090000"), Backup("20261201_101537"), Backup("20261129_120000") });
            var sut = CreateRunner(scanner, factory, stub, new StringWriter());

            // act
            var result = await sut.RunAsync(Options(CliCommand.Rollback));

            // assert
            Assert.Equal(ExitCode.Success, result);
            await mock.Received(1).RollbackAsync(@"B:\20261201_101537", Dst, Arg.Any<IProgress<SyncProgress>?>());
        }

        [Fact]
        public async Task RunAsync_rollback指定名稱_還原該份備份()
        {
            // arrange
            var (scanner, factory, mock) = CreateDoubles();
            var stub = Substitute.For<IBackupRepository>();
            stub.ListBackups(Src, Dst).Returns(new[] { Backup("20261130_090000"), Backup("20261201_101537") });
            var sut = CreateRunner(scanner, factory, stub, new StringWriter());

            // act
            var result = await sut.RunAsync(Options(CliCommand.Rollback) with { Backup = "20261130_090000" });

            // assert
            Assert.Equal(ExitCode.Success, result);
            await mock.Received(1).RollbackAsync(@"B:\20261130_090000", Dst, Arg.Any<IProgress<SyncProgress>?>());
        }

        [Theory]
        [InlineData(CliOptions.LatestBackup, "失敗：找不到任何備份")]
        [InlineData("19990101_000000", "失敗：找不到備份：19990101_000000")]
        public async Task RunAsync_rollback找不到備份_寫出錯誤_回傳1(string backup, string expected)
        {
            // arrange
            var (scanner, factory, _) = CreateDoubles();
            var stub = Substitute.For<IBackupRepository>();
            stub.ListBackups(Src, Dst).Returns(Array.Empty<BackupFolder>());
            var error = new StringWriter();
            var sut = CreateRunner(scanner, factory, stub, new StringWriter(), error);

            // act
            var result = await sut.RunAsync(Options(CliCommand.Rollback) with { Backup = backup });

            // assert
            Assert.Equal(ExitCode.Failure, result);
            Assert.Equal(expected, error.ToString().Trim());
        }

        [Fact]
        public async Task RunAsync_同步拋出例外_寫出錯誤_回傳1()
        {
            // arrange
            var (scanner, factory, stub) = CreateDoubles();
            SeedScan(scanner, new[] { Snap(Src, "a.txt") }, Array.Empty<FileSnapshot>());
            stub.ApplyAsync(default!, default!, default!, default).ReturnsForAnyArgs(Task.FromException(new IOException("磁碟已滿")));
            var error = new StringWriter();
            var sut = CreateRunner(scanner, factory, Substitute.For<IBackupRepository>(), new StringWriter(), error);

            // act
            var result = await sut.RunAsync(Options(CliCommand.Apply));

            // assert
            Assert.Equal(ExitCode.Failure, result);
            Assert.Contains("磁碟已滿", error.ToString());
        }

        private static CliOptions Options(CliCommand command)
        {
            return new CliOptions(command, Src, Dst, SyncMode.資料夾, false, CliOptions.LatestBackup, null);
        }

        private static (IFolderScanner, IFolderSynchronizerFactory, IFolderSynchronizer) CreateDoubles()
        {
            var synchronizer = Substitute.For<IFolderSynchronizer>();
            var factory = Substitute.For<IFolderSynchronizerFactory>();
            factory.Create(Arg.Any<SyncMode>()).Returns(synchronizer);
            return (Substitute.For<IFolderScanner>(), factory, synchronizer);
        }

        private static void SeedScan(IFolderScanner scanner, FileSnapshot[] source, FileSnapshot[] dest)
        {
            scanner.Scan(Src).Returns(source);
            scanner.Scan(Dst).Returns(dest);
        }

        private static CliRunner CreateRunner(IFolderScanner scanner, IFolderSynchronizerFactory factory, IBackupRepository backups, TextWriter output, TextWriter? error = null)
        {
            var settings = Substitute.For<IAppSettingsRepository>();
            settings.Load().Returns(new AppSettings { IgnoreFiles = Array.Empty<string>(), IgnoreFolders = Array.Empty<string>() });
            var directories = Substitute.For<IDirectoryProbe>();
            directories.Exists(Arg.Any<string>()).Returns(true);
            var diff = new FolderDiffService(scanner, new FolderComparer(Substitute.For<IFileHasher>()), new AppSettingsProvider(settings));
            var sync = new FolderSynchronizationService(factory, backups, Substitute.For<IAuditLog>());
            return new CliRunner(new FolderSyncService(diff, sync, directories), output, error ?? new StringWriter());
        }

        private static FileSnapshot Snap(string root, string relativePath)
        {
            return new FileSnapshot(relativePath, Path.Combine(root, relativePath), new DateTime(2023, 1, 1), 1);
        }

        private static BackupFolder Backup(string name)
        {
            return new BackupFolder(@"B:\" + name);
        }
    }
}
