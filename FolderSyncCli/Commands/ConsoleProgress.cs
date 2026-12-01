namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 同步寫出進度：階段開始、每跨過 10%、以及不計數的提示（如掃描中、站台離線）各輸出一行，避免灌爆 CI log。
    /// 回報可能來自多個執行緒且順序不定，只輸出比已印出更前進的百分比。
    /// 超過 30 秒沒有任何回報（如網路磁碟卡住）時輸出心跳，之後每 30 秒再提示一次，讓人分得出是卡住還是當掉。
    /// </summary>
    internal sealed class ConsoleProgress : IProgress<SyncProgress>, IDisposable
    {
        private const int Step = 10;
        private static readonly TimeSpan IdleThreshold = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(5);

        private readonly TextWriter _output;
        private readonly TimeProvider _clock;
        private readonly ITimer _timer;
        private readonly object _gate = new();
        private string? _stage;
        private int _percent;
        private SyncProgress? _last;
        private DateTimeOffset _lastActivity;
        private DateTimeOffset _lastNotice;
        private bool _disposed;

        public ConsoleProgress(TextWriter output, TimeProvider? clock = null)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _clock = clock ?? TimeProvider.System;
            _lastActivity = _lastNotice = _clock.GetUtcNow();
            _timer = _clock.CreateTimer(_ => CheckIdle(), null, CheckInterval, CheckInterval);
        }

        public void Report(SyncProgress value)
        {
            lock (_gate)
            {
                _last = value;
                _lastActivity = _lastNotice = _clock.GetUtcNow();
                WriteProgress(value);
            }
        }

        /// <summary>
        /// 由計時器定期呼叫；距上次回報或上次提示滿 30 秒才輸出，避免每次檢查都印。
        /// </summary>
        internal void CheckIdle()
        {
            lock (_gate)
            {
                var now = _clock.GetUtcNow();
                if (_disposed || now - _lastNotice < IdleThreshold)
                    return;

                var idleSeconds = (int)(now - _lastActivity).TotalSeconds;
                _output.WriteLine($"仍在處理：{_last?.ToString() ?? "準備中"}，已 {idleSeconds} 秒無進度");
                _lastNotice = now;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _disposed = true;
            }
            _timer.Dispose();
        }

        private void WriteProgress(SyncProgress value)
        {
            if (value.總數 == 0)
            {
                _output.WriteLine(value);
                _stage = value.階段;
                return;
            }

            var percent = value.已處理 * 100 / value.總數 / Step * Step;
            if (value.階段 != _stage || percent > _percent)
            {
                _output.WriteLine($"{value}（{percent}%）");
                _stage = value.階段;
                _percent = percent;
            }
        }
    }
}
