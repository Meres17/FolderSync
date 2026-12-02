namespace FolderSync.Domain.Exceptions
{
    /// <summary>
    /// 檔案被其他程式占用、重試後仍無法存取。繼承 IOException，既有以 IOException 判斷的流程不受影響。
    /// </summary>
    public class FileLockedException : IOException
    {
        public FileLockedException(string path, Exception? innerException = null)
            : this(path, null, innerException)
        {
        }

        private FileLockedException(string path, string? hint, Exception? innerException)
            : base(Compose(path, hint), innerException)
        {
            Path = path;
        }

        public string Path { get; }

        /// <summary>附上給使用者的處理建議，回傳新的例外。</summary>
        public FileLockedException WithHint(string hint)
        {
            return new FileLockedException(Path, hint, InnerException);
        }

        private static string Compose(string path, string? hint)
        {
            var message = $"檔案被其他程式占用，重試後仍無法存取：{path}";
            return hint is null ? message : $"{message}\n{hint}";
        }
    }
}
