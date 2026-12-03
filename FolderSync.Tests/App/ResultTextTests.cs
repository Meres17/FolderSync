using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class ResultTextTests
    {
        private const string Backup = "20261203_101500";

        [Fact]
        public void UpdateDone_列出分項計數備份名稱與回復方式()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt"), Changed("b.txt"), Changed("c.txt"), Deleted("d.txt") }, Array.Empty<FileStatus>());

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.站台, Backup);

            // assert
            Assert.Equal(
                "站台更新完成：共 4 個檔案（新增 1、覆蓋 2、刪除 1）\n" +
                $"備份名稱：{Backup}\n" +
                "接下來：開啟網站，確認畫面正常。\n" +
                "有問題：按「備份紀錄」→ 選這筆 →「還原備份」，可回到更新前。",
                result);
        }

        [Fact]
        public void UpdateDone_資料夾同步_改請確認現行資料夾()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.資料夾, Backup);

            // assert
            Assert.Contains($"接下來：確認{Terms.DestFolder}內容正確。", result);
            Assert.DoesNotContain("開啟網站", result);
        }

        [Fact]
        public void UpdateDone_取不到備份名稱_省略該行()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt") }, Array.Empty<FileStatus>());

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.站台, null);

            // assert
            Assert.DoesNotContain("備份名稱", result);
        }

        [Fact]
        public void UpdateDone_略過的檔案兩邊不同_提醒手動補上設定()
        {
            // arrange：只有「兩邊不同」要提醒，新版才有、現行才有的略過檔不算
            var plan = CreatePlan(new[] { Added("a.txt") }, new[] { Changed("web.config"), Added("new.json"), Deleted("logs\\app.log") });

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.站台, Backup);

            // assert
            Assert.EndsWith("注意：web.config 共 1 個檔案兩邊不同但沒有更新，新版若有新增設定請手動補上。", result);
        }

        [Fact]
        public void UpdateDone_兩邊不同超過三個_只列前三個並註明總數()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt") }, new[] { Changed("1.config"), Changed("2.config"), Changed("3.config"), Changed("4.config") });

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.站台, Backup);

            // assert
            Assert.Contains("注意：1.config、2.config、3.config 等 4 個檔案兩邊不同", result);
        }

        [Fact]
        public void UpdateDone_略過的檔案沒有兩邊不同_不提醒()
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt") }, new[] { Deleted("logs\\app.log") });

            // act
            var result = ResultText.UpdateDone(plan, SyncMode.站台, Backup);

            // assert
            Assert.DoesNotContain("注意", result);
        }

        [Theory]
        [InlineData(Backup, $"站台更新完成：1 個檔案，備份 {Backup}")]
        [InlineData(null, "站台更新完成：1 個檔案")]
        public void UpdateStatus_有備份名稱才附上(string? backupName, string expected)
        {
            // arrange
            var plan = CreatePlan(new[] { Added("a.txt") }, Array.Empty<FileStatus>());

            // act & assert
            Assert.Equal(expected, ResultText.UpdateStatus(plan, SyncMode.站台, backupName));
        }

        [Theory]
        [InlineData(SyncMode.站台, "接下來：開啟網站，確認畫面正常。")]
        [InlineData(SyncMode.資料夾, "接下來：確認現行資料夾內容正確。")]
        public void RestoreDone_寫明回到哪份備份與下一步(SyncMode mode, string expectedNext)
        {
            // act
            var result = ResultText.RestoreDone(Backup, mode);

            // assert
            Assert.Equal($"還原完成：已回到備份 {Backup} 更新前的狀態。\n{expectedNext}", result);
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
