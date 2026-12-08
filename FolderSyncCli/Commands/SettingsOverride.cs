namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 命令列指定、用來取代設定檔的設定（--ignore-files、--ignore-folders、--site-delay、--retention）。
    /// 有給的項目整個取代設定檔的值，沒給的項目（null）沿用設定檔；忽略清單給空陣列表示該項不忽略任何東西。
    /// </summary>
    internal sealed record SettingsOverride(string[]? IgnoreFiles, string[]? IgnoreFolders, int? SiteDelay, int? RetentionCount)
    {
        public bool IsEmpty => IgnoreFiles == null && IgnoreFolders == null && SiteDelay == null && RetentionCount == null;

        public AppSettings ApplyTo(AppSettings settings)
        {
            settings.IgnoreFiles = IgnoreFiles ?? settings.IgnoreFiles;
            settings.IgnoreFolders = IgnoreFolders ?? settings.IgnoreFolders;
            settings.SiteDelay = SiteDelay ?? settings.SiteDelay;
            settings.RetentionCount = RetentionCount ?? settings.RetentionCount;
            return settings;
        }
    }
}
