namespace FolderSync.Tests.Domain.Services
{
    public class FolderComparerTests
    {
        private static readonly IgnorePolicy NoIgnore = new(Array.Empty<string>(), Array.Empty<string>());
        private static readonly DateTime Older = new(2023, 1, 1);
        private static readonly DateTime Newer = new(2023, 6, 1);

        // 以「完整路徑 → 內容」模擬雜湊，避免碰檔案系統。
        private readonly Dictionary<string, string> _contents = new();
        private readonly IFileHasher _hasher;

        public FolderComparerTests()
        {
            _hasher = new FakeHasher(_contents);
        }

        [Fact]
        public void Compare_回傳新增刪除內容不同並排除內容相同()
        {
            // Arrange
            var source = new[]
            {
                Src("add.txt", "A"),
                Src("diff.txt", "NEW"),
                Src("same.txt", "S"),
            };
            var dest = new[]
            {
                Dst("diff.txt", "OLD"),
                Dst("same.txt", "S"),
                Dst("delete.txt", "D"),
            };

            // Act
            var result = NewComparer().Compare(source, dest, NoIgnore);

            // Assert
            Assert.Equal(3, result.Count);
            Assert.Contains(result, x => x.檔名 == "add.txt" && x.狀態 == CompareState.新增檔案);
            Assert.Contains(result, x => x.檔名 == "diff.txt" && x.狀態 == CompareState.內容不同);
            Assert.Contains(result, x => x.檔名 == "delete.txt" && x.狀態 == CompareState.刪除檔案);
            Assert.DoesNotContain(result, x => x.檔名 == "same.txt");
        }

        [Fact]
        public void Compare_套用忽略規則排除檔案()
        {
            // Arrange
            var ignore = new IgnorePolicy(new[] { "secret.txt" }, Array.Empty<string>());
            var source = new[] { Src("secret.txt", "X"), Src("keep.txt", "K") };
            var dest = Array.Empty<FileSnapshot>();

            // Act
            var result = NewComparer().Compare(source, dest, ignore);

            // Assert
            Assert.Single(result);
            Assert.Equal("keep.txt", result[0].檔名);
        }

        [Fact]
        public void Compare_全部內容相同_回傳空清單()
        {
            // Arrange
            var source = new[] { Src("a.txt", "A"), Src("b.txt", "B") };
            var dest = new[] { Dst("a.txt", "A"), Dst("b.txt", "B") };

            // Act
            var result = NewComparer().Compare(source, dest, NoIgnore);

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public void Compare_依狀態再相對路徑排序()
        {
            // Arrange
            var source = new[]
            {
                Src("z_add.txt", "Z"),   // 新增
                Src("a_add.txt", "A"),   // 新增
                Src("diff.txt", "NEW"),  // 內容不同
            };
            var dest = new[]
            {
                Dst("diff.txt", "OLD"),  // 內容不同
                Dst("del.txt", "D"),     // 刪除
            };

            // Act
            var result = NewComparer().Compare(source, dest, NoIgnore);

            // Assert：先依狀態（新增 < 刪除 < 內容不同）排序
            var states = result.Select(x => x.狀態).ToList();
            Assert.Equal(states.OrderBy(x => x).ToList(), states);

            // 同狀態內依相對路徑排序
            var adds = result.Where(x => x.狀態 == CompareState.新增檔案).Select(x => x.檔名).ToList();
            Assert.Equal(new[] { "a_add.txt", "z_add.txt" }, adds);
        }

        [Fact]
        public void CompareIgnored_只回傳符合忽略規則的差異檔案()
        {
            // arrange
            var ignore = new IgnorePolicy(new[] { "secret.txt" }, Array.Empty<string>());
            var source = new[] { Src("secret.txt", "X"), Src("keep.txt", "K") };
            var dest = Array.Empty<FileSnapshot>();

            // act
            var result = NewComparer().CompareIgnored(source, dest, ignore);

            // assert
            var file = Assert.Single(result);
            Assert.Equal("secret.txt", file.檔名);
            Assert.Equal(CompareState.新增檔案, file.狀態);
        }

        [Fact]
        public void CompareIgnored_忽略檔案內容相同_不列出()
        {
            // arrange
            var ignore = new IgnorePolicy(new[] { "appsettings*.json", "web.config" }, Array.Empty<string>());
            var source = new[] { Src("appsettings.json", "{}"), Src("web.config", "NEW") };
            var dest = new[] { Dst("appsettings.json", "{}"), Dst("web.config", "OLD") };

            // act
            var result = NewComparer().CompareIgnored(source, dest, ignore);

            // assert
            var file = Assert.Single(result);
            Assert.Equal("web.config", file.檔名);
            Assert.Equal(CompareState.內容不同, file.狀態);
        }

        [Fact]
        public void CompareIgnored_忽略資料夾下僅存在目標的檔案_列為刪除檔案()
        {
            // arrange
            var ignore = new IgnorePolicy(Array.Empty<string>(), new[] { "logs" });
            var source = Array.Empty<FileSnapshot>();
            var dest = new[] { Dst("logs\\app.log", "L"), Dst("other.txt", "O") };

            // act
            var result = NewComparer().CompareIgnored(source, dest, ignore);

            // assert
            var file = Assert.Single(result);
            Assert.Equal("logs\\app.log", file.相對路徑);
            Assert.Equal(CompareState.刪除檔案, file.狀態);
        }

        private FolderComparer NewComparer()
        {
            return new FolderComparer(_hasher);
        }

        // 來源一律較新、目標一律較舊：時間永遠不同，確保判定只看內容。
        private FileSnapshot Src(string relativePath, string content)
        {
            return Snap("src\\" + relativePath, relativePath, content, Newer);
        }

        private FileSnapshot Dst(string relativePath, string content)
        {
            return Snap("dst\\" + relativePath, relativePath, content, Older);
        }

        private FileSnapshot Snap(string fullPath, string relativePath, string content, DateTime time)
        {
            _contents[fullPath] = content;
            return new FileSnapshot(relativePath, fullPath, time, content.Length);
        }

        private sealed class FakeHasher : IFileHasher
        {
            private readonly Dictionary<string, string> _contents;

            public FakeHasher(Dictionary<string, string> contents)
            {
                _contents = contents;
            }

            public string Hash(string fullPath)
            {
                return _contents[fullPath];
            }
        }
    }
}
