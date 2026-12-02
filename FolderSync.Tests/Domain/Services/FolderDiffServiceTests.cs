
using NSubstitute;

namespace FolderSync.Tests.Domain.Services
{
    public class FolderDiffServiceTests
    {
        [Fact]
        public void GetDiff_掃描來源與目標後比對產生差異()
        {
            // Arrange
            var scanner = Substitute.For<IFolderScanner>();
            scanner.Scan("src").Returns(new[] { new FileSnapshot("a.txt", "full\\a.txt", new DateTime(2023, 1, 1), 0) });
            scanner.Scan("dst").Returns(Array.Empty<FileSnapshot>());
            var repo = Substitute.For<IAppSettingsRepository>();
            repo.Load().Returns(new AppSettings());
            var sut = new FolderDiffService(scanner, new FolderComparer(Substitute.For<IFileHasher>()), new AppSettingsProvider(repo));

            // Act
            var diff = sut.GetDiff("src", "dst");

            // Assert
            Assert.Single(diff);
            Assert.Equal(CompareState.新增檔案, diff[0].狀態);
        }

        [Fact]
        public void GetPlan_依設定的忽略規則_分出變更與略過清單()
        {
            // arrange
            var stub = Substitute.For<IFolderScanner>();
            stub.Scan("src").Returns(new[]
            {
                new FileSnapshot("appsettings.Production.json", "full\\appsettings.Production.json", new DateTime(2023, 1, 1), 0),
                new FileSnapshot("a.txt", "full\\a.txt", new DateTime(2023, 1, 1), 0),
            });
            stub.Scan("dst").Returns(Array.Empty<FileSnapshot>());
            var sut = new FolderDiffService(stub, new FolderComparer(Substitute.For<IFileHasher>()), CreateSettings(new AppSettings()));

            // act
            var result = sut.GetPlan("src", "dst");

            // assert
            Assert.Equal("a.txt", Assert.Single(result.變更).檔名);
            Assert.Equal("appsettings.Production.json", Assert.Single(result.略過).檔名);
        }

        [Fact]
        public void GetPlan_先回報掃描中_比對總數為兩側路徑聯集且含忽略檔案()
        {
            // arrange
            var stub = Substitute.For<IFolderScanner>();
            stub.Scan("src").Returns(new[] { Snap("a.txt"), Snap("b.txt"), Snap("web.config") });
            stub.Scan("dst").Returns(new[] { Snap("b.txt"), Snap("c.txt") });
            var settings = CreateSettings(new AppSettings { IgnoreFiles = new[] { "web.config" }, IgnoreFolders = Array.Empty<string>() });
            var sut = new FolderDiffService(stub, new FolderComparer(Substitute.For<IFileHasher>()), settings);
            var fake = new RecordingProgress();

            // act
            sut.GetPlan("src", "dst", fake);

            // assert
            Assert.Equal(new SyncProgress("掃描中…", 0, 0), fake.Reports.First());
            Assert.Contains(new SyncProgress("比對", 0, 4), fake.Reports);
            Assert.Contains(new SyncProgress("比對", 4, 4), fake.Reports);
        }

        [Fact]
        public void GetDiff_回報比對完成數()
        {
            // arrange
            var stub = Substitute.For<IFolderScanner>();
            stub.Scan("src").Returns(new[] { Snap("a.txt") });
            stub.Scan("dst").Returns(new[] { Snap("b.txt") });
            var sut = new FolderDiffService(stub, new FolderComparer(Substitute.For<IFileHasher>()), CreateSettings(new AppSettings()));
            var fake = new RecordingProgress();

            // act
            sut.GetDiff("src", "dst", fake);

            // assert
            Assert.Contains(new SyncProgress("比對", 2, 2), fake.Reports);
        }

        [Fact]
        public void GetDiff_路徑只差大小寫_比對總數算同一檔案()
        {
            // arrange
            var stub = Substitute.For<IFolderScanner>();
            stub.Scan("src").Returns(new[] { Snap("SVG\\a.svg") });
            stub.Scan("dst").Returns(new[] { Snap("svg\\a.svg") });
            var sut = new FolderDiffService(stub, new FolderComparer(Substitute.For<IFileHasher>()), CreateSettings(new AppSettings()));
            var fake = new RecordingProgress();

            // act
            sut.GetDiff("src", "dst", fake);

            // assert
            Assert.Contains(new SyncProgress("比對", 1, 1), fake.Reports);
        }

        private static FileSnapshot Snap(string relativePath)
        {
            return new FileSnapshot(relativePath, "full\\" + relativePath, new DateTime(2023, 1, 1), 0);
        }

        // 同步記錄每次回報；Progress<T> 會丟到執行緒池，斷言時可能還沒收到。
        private sealed class RecordingProgress : IProgress<SyncProgress>
        {
            private readonly object _gate = new();
            private readonly List<SyncProgress> _reports = new();

            public IReadOnlyList<SyncProgress> Reports
            {
                get
                {
                    lock (_gate)
                    {
                        return _reports.ToList();
                    }
                }
            }

            public void Report(SyncProgress value)
            {
                lock (_gate)
                {
                    _reports.Add(value);
                }
            }
        }

        private static AppSettingsProvider CreateSettings(AppSettings settings)
        {
            var repo = Substitute.For<IAppSettingsRepository>();
            repo.Load().Returns(settings);
            return new AppSettingsProvider(repo);
        }
    }
}
