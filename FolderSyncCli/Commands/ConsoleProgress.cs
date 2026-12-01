namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 同步寫出進度：階段開始、每跨過 10%、以及不計數的提示（如掃描中、站台離線）各輸出一行，避免灌爆 CI log。
    /// 回報可能來自多個執行緒且順序不定，只輸出比已印出更前進的百分比。
    /// </summary>
    internal sealed class ConsoleProgress : IProgress<SyncProgress>
    {
        private const int Step = 10;

        private readonly TextWriter _output;
        private readonly object _gate = new();
        private string? _stage;
        private int _percent;

        public ConsoleProgress(TextWriter output)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
        }

        public void Report(SyncProgress value)
        {
            lock (_gate)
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
}
