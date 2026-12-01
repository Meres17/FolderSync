namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 結束代碼，供 CI 判斷成敗；沒有差異也算成功。
    /// </summary>
    internal static class ExitCode
    {
        public const int Success = 0;
        public const int Failure = 1;
        public const int ArgumentError = 2;
    }
}
