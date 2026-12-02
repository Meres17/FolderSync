using NSubstitute;

namespace FolderSync.Tests.Domain.Services
{
    public class FolderComparerTests
    {
        private static readonly IgnorePolicy NoIgnore = new(Array.Empty<string>(), Array.Empty<string>());
        private static readonly DateTime Older = new(2023, 1, 1);
        private static readonly DateTime Newer = new(2023, 6, 1);

        [Fact]
        public void Compare_回傳新增刪除內容不同並排除內容相同()
        {
            // arrange
            var source = new[] { Src("add.txt", "A"), Src("diff.txt", "NEW"), Src("same.txt", "S") };
            var dest = new[] { Dst("diff.txt", "OLD"), Dst("same.txt", "S"), Dst("delete.txt", "D") };
            var sut = CreateComparer();

            // act
            var result = sut.Compare(source, dest, NoIgnore);

            // assert
            Assert.Equal(3, result.Count);
            Assert.Contains(result, x => x.檔名 == "add.txt" && x.狀態 == CompareState.新增檔案);
            Assert.Contains(result, x => x.檔名 == "diff.txt" && x.狀態 == CompareState.內容不同);
            Assert.Contains(result, x => x.檔名 == "delete.txt" && x.狀態 == CompareState.刪除檔案);
            Assert.DoesNotContain(result, x => x.檔名 == "same.txt");
        }

        [Fact]
        public void Compare_大小不同_不計算雜湊直接判定內容不同()
        {
            // arrange
            var source = new[] { Src("a.txt", "LONGER") };
            var dest = new[] { Dst("a.txt", "S") };
            var mock = Substitute.For<IFileHasher>();
            var sut = new FolderComparer(mock);

            // act
            var result = sut.Compare(source, dest, NoIgnore);

            // assert
            Assert.Equal(CompareState.內容不同, Assert.Single(result).狀態);
            mock.DidNotReceive().Hash(Arg.Any<string>());
        }

        [Fact]
        public void Compare_套用忽略規則排除檔案()
        {
            // arrange
            var ignore = new IgnorePolicy(new[] { "secret.txt" }, Array.Empty<string>());
            var source = new[] { Src("secret.txt", "X"), Src("keep.txt", "K") };
            var sut = CreateComparer();

            // act
            var result = sut.Compare(source, Array.Empty<FileSnapshot>(), ignore);

            // assert
            Assert.Equal("keep.txt", Assert.Single(result).檔名);
        }

        [Fact]
        public void Compare_全部內容相同_回傳空清單()
        {
            // arrange
            var source = new[] { Src("a.txt", "A"), Src("b.txt", "B") };
            var dest = new[] { Dst("a.txt", "A"), Dst("b.txt", "B") };
            var sut = CreateComparer();

            // act
            var result = sut.Compare(source, dest, NoIgnore);

            // assert
            Assert.Empty(result);
        }

        [Fact]
        public void Compare_依狀態再相對路徑排序()
        {
            // arrange
            var source = new[] { Src("z_add.txt", "Z"), Src("a_add.txt", "A"), Src("diff.txt", "NEW") };
            var dest = new[] { Dst("diff.txt", "OLD"), Dst("del.txt", "D") };
            var sut = CreateComparer();

            // act
            var result = sut.Compare(source, dest, NoIgnore);

            // assert：先依狀態（新增 < 刪除 < 內容不同），同狀態內依相對路徑
            Assert.Equal(new[] { "a_add.txt", "z_add.txt", "del.txt", "diff.txt" }, result.Select(x => x.檔名));
        }

        [Fact]
        public void Compare_路徑只差大小寫_視為同一檔案()
        {
            // arrange
            var source = new[] { Src("images\\SVG\\same.svg", "S"), Src("images\\SVG\\diff.svg", "NEW") };
            var dest = new[] { Dst("images\\svg\\same.svg", "S"), Dst("images\\svg\\diff.svg", "OLD") };
            var sut = CreateComparer();

            // act
            var result = sut.Compare(source, dest, NoIgnore);

            // assert：不得出現新增或刪除，只剩內容不同的那一筆
            var file = Assert.Single(result);
            Assert.Equal("images\\SVG\\diff.svg", file.相對路徑);
            Assert.Equal(CompareState.內容不同, file.狀態);
        }

        [Fact]
        public void CompareIgnored_只回傳符合忽略規則的差異檔案()
        {
            // arrange
            var ignore = new IgnorePolicy(new[] { "secret.txt" }, Array.Empty<string>());
            var source = new[] { Src("secret.txt", "X"), Src("keep.txt", "K") };
            var sut = CreateComparer();

            // act
            var result = sut.CompareIgnored(source, Array.Empty<FileSnapshot>(), ignore);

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
            var sut = CreateComparer();

            // act
            var result = sut.CompareIgnored(source, dest, ignore);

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
            var dest = new[] { Dst("logs\\app.log", "L"), Dst("other.txt", "O") };
            var sut = CreateComparer();

            // act
            var result = sut.CompareIgnored(Array.Empty<FileSnapshot>(), dest, ignore);

            // assert
            var file = Assert.Single(result);
            Assert.Equal("logs\\app.log", file.相對路徑);
            Assert.Equal(CompareState.刪除檔案, file.狀態);
        }

        private static FolderComparer CreateComparer()
        {
            return new FolderComparer(new FakeHasher());
        }

        // 來源一律較新、目標一律較舊：時間永遠不同，確保判定只看內容。
        private static FileSnapshot Src(string relativePath, string content)
        {
            return Snap("src", relativePath, content, Newer);
        }

        private static FileSnapshot Dst(string relativePath, string content)
        {
            return Snap("dst", relativePath, content, Older);
        }

        // 內容接在完整路徑的 # 之後，由 FakeHasher 取出當作雜湊，不碰檔案系統。
        private static FileSnapshot Snap(string side, string relativePath, string content, DateTime time)
        {
            return new FileSnapshot(relativePath, $"{side}\\{relativePath}#{content}", time, content.Length);
        }

        private sealed class FakeHasher : IFileHasher
        {
            public string Hash(string fullPath)
            {
                return fullPath[(fullPath.IndexOf('#') + 1)..];
            }
        }
    }
}
