using Avalonia.Controls.Documents;
using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class PathTextTests
    {
        [Theory]
        [InlineData(@"C:\Users\syz\Temp\ui_test\來源_新版", @"C:\...\ui_test\來源_新版")]
        [InlineData(@"C:\Users\syz\Temp\ui_test\來源_新版\", @"C:\...\ui_test\來源_新版")]
        [InlineData(@"D:\inetpub\Site01\wwwroot\WebSite", @"D:\...\wwwroot\WebSite")]
        [InlineData(@"\\server\share\deploy\v2\a\WebSite", @"\\server\share\...\a\WebSite")]
        public void Short_超過三層_保留磁碟機與最後兩層(string path, string expected)
        {
            // act
            var result = PathText.Short(path);

            // assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(@"D:\Site", @"D:\Site")]
        [InlineData(@"D:\inetpub\Site", @"D:\inetpub\Site")]
        [InlineData(@"D:\inetpub\Site\", @"D:\inetpub\Site")]
        [InlineData(@"D:\inetpub\wwwroot\WebSite", @"D:\inetpub\wwwroot\WebSite")]
        [InlineData(@"\\server\share\deploy\v2\WebSite", @"\\server\share\deploy\v2\WebSite")]
        public void Short_三層以內_照原樣顯示(string path, string expected)
        {
            // act
            var result = PathText.Short(path);

            // assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(@"C:\etc\forest\frog\pond", @"新版資料夾（來源） — C:\...\frog\pond")]
        [InlineData(@"D:\Site", @"新版資料夾（來源） — D:\Site")]
        public void Label_有路徑_不論長短都補上縮短路徑(string path, string expected)
        {
            // act
            var result = PathText.Label("新版資料夾（來源）", path, missing: false);

            // assert
            Assert.Equal(expected, Text(result));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Label_路徑空白_只顯示標籤(string path)
        {
            // act
            var result = PathText.Label("新版資料夾（來源）", path, missing: true);

            // assert
            Assert.Equal("新版資料夾（來源）", Text(result));
        }

        [Fact]
        public void Label_資料夾不存在_提示插在路徑前面()
        {
            // act
            var result = PathText.Label("新版資料夾（來源）", @"C:\etc\forest\frog\pond", missing: true);

            // assert
            Assert.Equal(@"新版資料夾（來源） — [找不到此資料夾] C:\...\frog\pond", Text(result));
        }

        private static string Text(IReadOnlyList<Inline> inlines)
        {
            return string.Concat(inlines.OfType<Run>().Select(x => x.Text));
        }
    }
}
