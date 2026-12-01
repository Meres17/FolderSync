namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 命令列參數不合法；與執行失敗區分，對應結束代碼 2。
    /// </summary>
    internal class CliArgumentException : Exception
    {
        public CliArgumentException(string message) : base(message)
        {
        }
    }
}
