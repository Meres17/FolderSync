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

        [Fact]
        public void CheckIdle_未滿30秒無回報_不輸出()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            sut.Report(new SyncProgress("更新", 0, 10));
            clock.Advance(TimeSpan.FromSeconds(29));

            // act
            sut.CheckIdle();

            // assert
            Assert.Equal(new[] { "更新 0/10（0%）" }, Lines(output));
        }

        [Fact]
        public void CheckIdle_滿30秒無回報_輸出最後進度與無進度秒數()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            sut.Report(new SyncProgress("更新", 4, 10));
            clock.Advance(TimeSpan.FromSeconds(30));

            // act
            sut.CheckIdle();

            // assert
            Assert.Equal("仍在處理：更新 4/10，已 30 秒無進度", Lines(output).Last());
        }

        [Fact]
        public void CheckIdle_尚未有任何回報_顯示準備中()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            clock.Advance(TimeSpan.FromSeconds(30));

            // act
            sut.CheckIdle();

            // assert
            Assert.Equal(new[] { "仍在處理：準備中，已 30 秒無進度" }, Lines(output));
        }

        [Fact]
        public void CheckIdle_提示後未再滿30秒_不重複輸出()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            clock.Advance(TimeSpan.FromSeconds(30));
            sut.CheckIdle();
            clock.Advance(TimeSpan.FromSeconds(29));

            // act
            sut.CheckIdle();

            // assert
            Assert.Single(Lines(output));
        }

        [Fact]
        public void CheckIdle_提示後再滿30秒_再輸出一次且秒數累計()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            clock.Advance(TimeSpan.FromSeconds(30));
            sut.CheckIdle();
            clock.Advance(TimeSpan.FromSeconds(30));

            // act
            sut.CheckIdle();

            // assert
            Assert.Equal("仍在處理：準備中，已 60 秒無進度", Lines(output).Last());
        }

        [Fact]
        public void CheckIdle_期間有新回報_重新計時()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            using var sut = new ConsoleProgress(output, clock);
            clock.Advance(TimeSpan.FromSeconds(20));
            sut.Report(new SyncProgress("更新", 1, 1000));
            clock.Advance(TimeSpan.FromSeconds(20));

            // act
            sut.CheckIdle();

            // assert
            Assert.Equal(new[] { "更新 1/1000（0%）" }, Lines(output));
        }

        [Fact]
        public void CheckIdle_已Dispose_不輸出()
        {
            // arrange
            var output = new StringWriter();
            var clock = new FakeClock();
            var sut = new ConsoleProgress(output, clock);
            sut.Dispose();
            clock.Advance(TimeSpan.FromSeconds(30));

            // act
            sut.CheckIdle();

            // assert
            Assert.Empty(Lines(output));
        }

        private static string[] Lines(StringWriter output)
        {
            return output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        }

        // 手動推進的時鐘；計時器不會自己觸發，改由測試直接呼叫 CheckIdle。
        private sealed class FakeClock : TimeProvider
        {
            private DateTimeOffset _now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

            public void Advance(TimeSpan span)
            {
                _now += span;
            }

            public override DateTimeOffset GetUtcNow()
            {
                return _now;
            }

            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            {
                return new IdleTimer();
            }
        }

        private sealed class IdleTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                return true;
            }

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}
