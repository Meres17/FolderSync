using Avalonia.Controls.Documents;
using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class PlanTextTests
    {
        [Fact]
        public void Summary_有變更_依狀態計數並帶略過數()
        {
            // arrange：各狀態數量刻意不同，計數對錯狀態時才抓得到
            var plan = CreatePlan(
                new[] { Added("b.txt"), Deleted("c.txt"), Deleted("e.txt"), Changed("a.txt"), Changed("d.txt"), Changed("f.txt") },
                new[] { Changed("web.config"), Added("appsettings.Production.json"), Deleted("logs\\app.log"), Changed("web.Debug.config") });

            // act
            var result = PlanText.Summary(plan);

            // assert
            Assert.Equal("比對完成：新增 1、覆蓋 3、刪除 2，符合忽略規則略過 4", result);
        }

        [Fact]
        public void Summary_沒有變更_顯示沒有需要更新的檔案()
        {
            // arrange
            var plan = CreatePlan(Array.Empty<FileStatus>(), Array.Empty<FileStatus>());

            // act
            var result = PlanText.Summary(plan);

            // assert
            Assert.Equal("比對完成：沒有需要更新的檔案，符合忽略規則略過 0", result);
        }

        [Fact]
        public void SkipLines_依狀態對應略過後的實際處理方式()
        {
            // arrange
            var plan = CreatePlan(
                Array.Empty<FileStatus>(),
                new[] { Changed("web.config"), Added("appsettings.Production.json"), Deleted("logs\\app.log") });

            // act
            var result = PlanText.SkipLines(plan);

            // assert
            Assert.Equal(new[] { "[不覆蓋｜兩邊不同]", $"[不複製｜{Terms.Source}才有]", $"[不刪除｜{Terms.Dest}才有]" }, result.Select(x => x.Tag));
            Assert.Equal(new[] { "web.config", "appsettings.Production.json", "logs\\app.log" }, result.Select(x => x.Text));
        }

        [Fact]
        public void SkipLines_三種處理方式_各用不同顏色()
        {
            // arrange
            var plan = CreatePlan(
                Array.Empty<FileStatus>(),
                new[] { Changed("web.config"), Added("appsettings.Production.json"), Deleted("logs\\app.log") });

            // act
            var result = PlanText.SkipLines(plan);

            // assert
            Assert.Equal(3, result.Select(x => x.TagBrush).Distinct().Count());
        }

        [Fact]
        public void ChangeLines_依狀態對應將執行的動作()
        {
            // arrange
            var plan = CreatePlan(
                new[] { Added("b.txt"), Deleted("c.txt"), Changed("a.txt") },
                Array.Empty<FileStatus>());

            // act
            var result = PlanText.ChangeLines(plan);

            // assert
            Assert.Equal(new[] { "[新增]", "[刪除]", "[覆蓋]" }, result.Select(x => x.Tag));
            Assert.Equal(new[] { "b.txt", "c.txt", "a.txt" }, result.Select(x => x.Text));
        }

        [Fact]
        public void ChangeLines_三種動作_各用不同顏色()
        {
            // arrange
            var plan = CreatePlan(
                new[] { Added("b.txt"), Deleted("c.txt"), Changed("a.txt") },
                Array.Empty<FileStatus>());

            // act
            var result = PlanText.ChangeLines(plan);

            // assert
            Assert.Equal(3, result.Select(x => x.TagBrush).Distinct().Count());
        }

        [Theory]
        [InlineData(CompareState.新增檔案, "新增")]
        [InlineData(CompareState.內容不同, "覆蓋")]
        [InlineData(CompareState.刪除檔案, "刪除")]
        public void Action_差異清單與確認視窗用同一組文字與顏色(CompareState state, string expected)
        {
            // arrange
            var plan = CreatePlan(new[] { Of(state) }, Array.Empty<FileStatus>());

            // act
            var result = PlanText.Action(state);
            var line = Assert.Single(PlanText.ChangeLines(plan));

            // assert
            Assert.Equal(expected, result.Text);
            Assert.Equal($"[{expected}]", line.Tag);
            Assert.Same(result.Brush, line.TagBrush);
        }

        [Fact]
        public void Action_刪除_用危險色()
        {
            // act & assert
            Assert.Same(TextColors.Danger, PlanText.Action(CompareState.刪除檔案).Brush);
        }

        [Fact]
        public void ConfirmMessage_列出兩個資料夾路徑_現行資料夾用危險色()
        {
            // arrange
            var plan = CreatePlan(new[] { Changed("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = PlanText.ConfirmMessage(plan, SyncMode.站台, new AppSettings());

            // assert：填反時只能從這裡看出來，路徑一定要出現；現行資料夾是會被改動的一邊
            Assert.Contains($"{Terms.SourceFolder}：src", Texts(result));
            Assert.Contains($"{Terms.DestFolder}：dst", DangerTexts(result));
        }

        [Fact]
        public void ConfirmMessage_變更依動作分項計數()
        {
            // arrange：各動作數量刻意不同，計數對錯狀態時才抓得到
            var plan = CreatePlan(
                new[] { Added("b.txt"), Deleted("c.txt"), Deleted("e.txt"), Changed("a.txt"), Changed("d.txt"), Changed("f.txt") },
                Array.Empty<FileStatus>());

            // act
            var result = PlanText.ConfirmMessage(plan, SyncMode.站台, new AppSettings());

            // assert
            Assert.Contains(" 個檔案要更新：新增 1、覆蓋 3、刪除 2。", Texts(result));
        }

        [Fact]
        public void ConfirmMessage_有刪除_另起一行警示刪除數()
        {
            // arrange
            var plan = CreatePlan(new[] { Deleted("c.txt"), Deleted("e.txt"), Changed("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = PlanText.ConfirmMessage(plan, SyncMode.站台, new AppSettings());

            // assert
            Assert.Contains($"注意：會刪除{Terms.DestFolder}中 2 個檔案（{Terms.SourceFolder}沒有的檔案）。", DangerTexts(result));
        }

        [Fact]
        public void ConfirmMessage_沒有刪除_不顯示刪除警示()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("b.txt"), Changed("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = PlanText.ConfirmMessage(plan, SyncMode.站台, new AppSettings());

            // assert
            Assert.DoesNotContain(Texts(result), x => x!.StartsWith("注意：會刪除"));
        }

        [Theory]
        [InlineData(SyncMode.站台, Terms.SiteMode, " 嗎？（執行期間網站會暫停）")]
        [InlineData(SyncMode.資料夾, Terms.FolderMode, " 嗎？（不暫停網站）")]
        public void ConfirmMessage_顯示模式名稱並說明是否暫停網站(SyncMode mode, string name, string expected)
        {
            // arrange
            var plan = CreatePlan(new[] { Changed("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = PlanText.ConfirmMessage(plan, mode, new AppSettings());

            // assert
            Assert.Contains(name, Texts(result));
            Assert.Contains(expected, Texts(result));
        }

        private static List<string?> Texts(IReadOnlyList<Inline> inlines)
        {
            return inlines.OfType<Run>().Select(x => x.Text).ToList();
        }

        private static List<string?> DangerTexts(IReadOnlyList<Inline> inlines)
        {
            return inlines.OfType<Run>().Where(x => x.Foreground == TextColors.Danger).Select(x => x.Text).ToList();
        }

        private static UpdatePlan CreatePlan(FileStatus[] changes, FileStatus[] skipped)
        {
            return new UpdatePlan("src", "dst", changes, skipped);
        }

        private static FileStatus Of(CompareState state)
        {
            return state switch
            {
                CompareState.新增檔案 => Added("a.txt"),
                CompareState.刪除檔案 => Deleted("a.txt"),
                _ => Changed("a.txt"),
            };
        }

        private static FileStatus Added(string path)
        {
            return new FileStatus(path, "src\\" + path, null, null, null, sameContent: false);
        }

        private static FileStatus Deleted(string path)
        {
            return new FileStatus(path, null, null, "dst\\" + path, null, sameContent: false);
        }

        private static FileStatus Changed(string path)
        {
            return new FileStatus(path, "src\\" + path, null, "dst\\" + path, null, sameContent: false);
        }
    }
}
