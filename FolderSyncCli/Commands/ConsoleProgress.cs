namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 同步寫出進度：只在階段開始、階段完成或不計數的提示時輸出，避免灌爆 CI log。
    /// </summary>
    internal sealed class ConsoleProgress : IProgress<SyncProgress>
    {
        private readonly TextWriter _output;
        private readonly object _gate = new();
        private string? _stage;

        public ConsoleProgress(TextWriter output)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
        }

        public void Report(SyncProgress value)
        {
            lock (_gate)
            {
                if (value.總數 == 0 || value.已處理 == value.總數 || value.階段 != _stage)
                {
                    _output.WriteLine(value);
                }
                _stage = value.階段;
            }
        }
    }
}
