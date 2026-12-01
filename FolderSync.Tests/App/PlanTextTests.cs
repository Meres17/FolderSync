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
            Assert.Equal("比對完成：新增 1、刪除 2、內容不同 3，符合忽略規則略過 4", result);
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
            Assert.Equal(new[] { "[不覆蓋｜兩邊不同]", "[不複製｜來源才有]", "[不刪除｜目標才有]" }, result.Select(x => x.Tag));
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

        private static UpdatePlan CreatePlan(FileStatus[] changes, FileStatus[] skipped)
        {
            return new UpdatePlan("src", "dst", changes, skipped);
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
