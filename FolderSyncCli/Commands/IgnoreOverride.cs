namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 命令列指定的忽略清單（--ignore-files、--ignore-folders）。
    /// 有給的那一項整個取代設定檔的清單，沒給的那一項（null）沿用設定檔；空陣列表示該項不忽略任何東西。
    /// </summary>
    internal sealed record IgnoreOverride(string[]? Files, string[]? Folders)
    {
        public AppSettings ApplyTo(AppSettings settings)
        {
            settings.IgnoreFiles = Files ?? settings.IgnoreFiles;
            settings.IgnoreFolders = Folders ?? settings.IgnoreFolders;
            return settings;
        }
    }
}
