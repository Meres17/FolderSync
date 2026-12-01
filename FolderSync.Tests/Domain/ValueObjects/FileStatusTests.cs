
namespace FolderSync.Tests.Domain.ValueObjects
{
    public class FileStatusTests
    {
        [Theory]
        [InlineData(null, null, false, CompareState.不存在)]
        [InlineData(null, "dest/a.txt", false, CompareState.刪除檔案)]
        [InlineData("source/a.txt", null, false, CompareState.新增檔案)]
        [InlineData("source/a.txt", "dest/a.txt", true, CompareState.內容相同)]
        [InlineData("source/a.txt", "dest/a.txt", false, CompareState.內容不同)]
        public void GetState_依兩側是否存在與內容是否相同判斷(string? sourcePath, string? destPath, bool sameContent, CompareState expect)
        {
            // Act
            var result = FileStatus.GetState(sourcePath, destPath, sameContent);

            // Assert
            Assert.Equal(expect, result);
        }

        [Theory]
        [InlineData(FileSide.來源, "source/test.txt")]
        [InlineData(FileSide.目標, "dest/test.txt")]
        public void PathOf_回傳對應側的路徑(FileSide side, string expected)
        {
            // Arrange
            var sut = new FileStatus("test.txt", "source/test.txt", null, "dest/test.txt", null, sameContent: false);

            // Act
            var result = sut.PathOf(side);

            // Assert
            Assert.Equal(expected, result);
        }
    }
}
