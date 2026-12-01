namespace FolderSync.Infrastructure
{
    /// <summary>
    /// 程式自己的檔案一律放在執行檔所在資料夾（不受呼叫端工作目錄影響，CLI 從任何目錄呼叫都一致）。
    /// 要改放位置只改這裡。
    /// </summary>
    public static class AppPaths
    {
        public static string BaseDirectory => AppContext.BaseDirectory;

        public static string SettingsFile => Path.Combine(BaseDirectory, "appsettings.json");

        public static string LogFile => Path.Combine(BaseDirectory, "logs", "foldersync.log");

        public static string EnvironmentFile => Path.Combine(BaseDirectory, "environment.txt");

        /// <summary>站台模式要複製到目標的離線頁範本。</summary>
        public static string OfflinePageTemplate => Path.Combine(BaseDirectory, "App_offline.htm");

        /// <summary>備份根目錄；底下再依「來源名稱_目標名稱」分組。</summary>
        public static string BackupRoot => Path.Combine(BaseDirectory, "Backup");
    }
}
