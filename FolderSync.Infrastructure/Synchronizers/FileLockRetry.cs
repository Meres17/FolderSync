namespace FolderSync.Infrastructure.Synchronizers
{
    /// <summary>
    /// 檔案被其他程序占用時等待後重試。站台放上 App_offline.htm 後，IIS 最多等 shutdownTimeLimit（預設 10 秒）
    /// 就會結束站台程序並釋放 dll，固定等待 SiteDelay 不一定夠；其他 IO 錯誤（找不到檔案、權限不足等）不重試，直接拋出。
    /// </summary>
    internal sealed class FileLockRetry
    {
        private const int SharingViolation = 32;
        private const int LockViolation = 33;
        private const int UserMappedFile = 1224;

        private readonly int _maxAttempts;
        private readonly TimeSpan _delay;

        /// <param name="maxAttempts">含第一次在內的嘗試次數。</param>
        public FileLockRetry(int maxAttempts, TimeSpan delay)
        {
            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAttempts), "嘗試次數至少 1 次");
            }

            _maxAttempts = maxAttempts;
            _delay = delay;
        }

        /// <summary>預設每秒重試一次，最多等約 15 秒（SiteDelay 5 秒＋IIS 預設 10 秒，留一倍餘裕）。</summary>
        public static FileLockRetry Default { get; } = new(15, TimeSpan.FromSeconds(1));

        /// <param name="path">被操作的檔案，重試用完時寫進錯誤訊息。</param>
        /// <param name="cancellationToken">其他檔案已失敗時取消，不必等滿重試次數。</param>
        public async ValueTask RunAsync(string path, Action action, CancellationToken cancellationToken = default)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    action();
                    return;
                }
                catch (IOException ex) when (IsLocked(ex))
                {
                    if (attempt >= _maxAttempts)
                    {
                        throw new FileLockedException(path, ex);
                    }
                }

                await Task.Delay(_delay, cancellationToken);
            }
        }

        private static bool IsLocked(IOException ex)
        {
            return (ex.HResult & 0xFFFF) is SharingViolation or LockViolation or UserMappedFile;
        }
    }
}
