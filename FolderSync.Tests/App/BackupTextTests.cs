using Avalonia.Controls.Documents;
using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class BackupTextTests
    {
        private const string Oldest = "20261201_090000";
        private const string Middle = "20261202_100000";
        private const string Latest = "20261202_180220";

        [Fact]
        public void RestoreConfirm_選到較舊的備份_紅字標出較新份數與最新名稱()
        {
            // arrange：清單刻意不依時間排列，確認不依賴清單順序
            var all = CreateBackups(Middle, Latest, Oldest);

            // act
            var result = BackupText.RestoreConfirm(Backup(Oldest), all, SyncMode.站台, "D:\\site");

            // assert
            Assert.Equal(new[] { "注意：這不是最新的備份，比它新的還有 2 份，最新的是 20261202_180220。" }, DangerTexts(result));
        }

        [Fact]
        public void RestoreConfirm_選到最新的備份_沒有紅字警告()
        {
            // arrange
            var all = CreateBackups(Oldest, Middle, Latest);

            // act
            var result = BackupText.RestoreConfirm(Backup(Latest), all, SyncMode.站台, "D:\\site");

            // assert
            Assert.Empty(DangerTexts(result));
            Assert.Equal("確定要將備份 ", Texts(result)[0]);
        }

        [Theory]
        [InlineData(SyncMode.站台, "嗎？（執行期間網站會暫停）")]
        [InlineData(SyncMode.資料夾, "嗎？（不暫停網站）")]
        public void RestoreConfirm_寫明還原到現行資料夾並說明是否暫停網站(SyncMode mode, string expected)
        {
            // arrange
            var all = CreateBackups(Oldest, Latest);

            // act
            var result = BackupText.RestoreConfirm(Backup(Latest), all, mode, "D:\\site");

            // assert
            Assert.Contains($" 還原到{Terms.DestFolder}", Texts(result));
            Assert.Contains(expected, Texts(result));
        }

        [Fact]
        public void DeleteConfirm_含最新的備份_由新到舊列出且最新標紅並警告()
        {
            // arrange
            var all = CreateBackups(Oldest, Middle, Latest);
            var selected = CreateBackups(Oldest, Latest);

            // act
            var result = BackupText.DeleteConfirm(selected, all);

            // assert
            Assert.Equal(new[] { "確定刪除以下 2 筆備份紀錄嗎？", "20261202_180220（最新）", Oldest, "注意：含最新的備份，刪除後就無法還原上次更新。" }, Texts(result));
            Assert.Equal(new[] { "20261202_180220（最新）", "注意：含最新的備份，刪除後就無法還原上次更新。" }, DangerTexts(result));
        }

        [Fact]
        public void DeleteConfirm_不含最新的備份_沒有紅字()
        {
            // arrange
            var all = CreateBackups(Oldest, Middle, Latest);
            var selected = CreateBackups(Oldest, Middle);

            // act
            var result = BackupText.DeleteConfirm(selected, all);

            // assert
            Assert.Equal(new[] { "確定刪除以下 2 筆備份紀錄嗎？", Middle, Oldest }, Texts(result));
            Assert.Empty(DangerTexts(result));
        }

        [Fact]
        public void DeleteConfirm_超過十筆_只列最新十筆並註明總數()
        {
            // arrange：12 筆為 20261201_000000 ~ 20261201_000011
            var selected = CreateSequentialBackups(12);

            // act
            var result = BackupText.DeleteConfirm(selected, selected);

            // assert
            var texts = Texts(result);
            Assert.Equal(1 + 10 + 1 + 1, texts.Count);//標題＋十筆＋總數＋含最新警告
            Assert.Equal("20261201_000011（最新）", texts[1]);
            Assert.Equal("20261201_000002", texts[10]);
            Assert.Equal("…等共 12 筆", texts[11]);
        }

        private static BackupFolder Backup(string name)
        {
            return new BackupFolder(Path.Combine("C:\\Backup\\src_dst", name));
        }

        private static List<BackupFolder> CreateBackups(params string[] names)
        {
            return names.Select(Backup).ToList();
        }

        private static List<BackupFolder> CreateSequentialBackups(int count)
        {
            return Enumerable.Range(0, count).Select(i => Backup($"20261201_{i:000000}")).ToList();
        }

        private static List<string?> Texts(IReadOnlyList<Inline> inlines)
        {
            return inlines.OfType<Run>().Select(x => x.Text).ToList();
        }

        private static List<string?> DangerTexts(IReadOnlyList<Inline> inlines)
        {
            return inlines.OfType<Run>().Where(x => x.Foreground == TextColors.Danger).Select(x => x.Text).ToList();
        }
    }
}
