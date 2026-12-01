using FolderSyncCli.Commands;

namespace FolderSync.Tests.Cli
{
    public class ConsoleProgressTests
    {
        [Fact]
        public void Report_階段開始_輸出0百分比()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("比對", 0, 100));

            // assert
            Assert.Equal(new[] { "比對 0/100（0%）" }, Lines(output));
        }

        [Fact]
        public void Report_同階段未跨過下一個10百分比_不輸出()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("比對", 0, 100));
            sut.Report(new SyncProgress("比對", 9, 100));

            // assert
            Assert.Equal(new[] { "比對 0/100（0%）" }, Lines(output));
        }

        [Fact]
        public void Report_一次跨過多格_只輸出一行並取整到10的倍數()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("更新", 0, 1000));
            sut.Report(new SyncProgress("更新", 408, 1000));

            // assert
            Assert.Equal(new[] { "更新 0/1000（0%）", "更新 408/1000（40%）" }, Lines(output));
        }

        [Fact]
        public void Report_多執行緒亂序回報較舊進度_不輸出()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("比對", 50, 100));
            sut.Report(new SyncProgress("比對", 30, 100));

            // assert
            Assert.Equal(new[] { "比對 50/100（50%）" }, Lines(output));
        }

        [Fact]
        public void Report_完成_輸出100百分比()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("備份", 95, 100));
            sut.Report(new SyncProgress("備份", 100, 100));

            // assert
            Assert.Equal("備份 100/100（100%）", Lines(output).Last());
        }

        [Fact]
        public void Report_換到下一個階段_從0百分比重新輸出()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("比對", 100, 100));
            sut.Report(new SyncProgress("備份", 0, 10));

            // assert
            Assert.Equal(new[] { "比對 100/100（100%）", "備份 0/10（0%）" }, Lines(output));
        }

        [Fact]
        public void Report_總數為0的提示_每次都輸出且不帶百分比()
        {
            // arrange
            var output = new StringWriter();
            using var sut = new ConsoleProgress(output);

            // act
            sut.Report(new SyncProgress("掃描中…", 0, 0));
            sut.Report(new SyncProgress("站台離線，等待 5 秒", 0, 0));

            // assert
            Assert.Equal(new[] { "掃描中…", "站台離線，等待 5 秒" }, Lines(output));
        }

        private static string[] Lines(StringWriter output)
        {
            return output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
