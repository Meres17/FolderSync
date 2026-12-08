namespace FolderSync.Domain.ValueObjects
{
    /// <summary>
    /// 備份分組：同一組的備份放在同一個資料夾，共用保留份數，還原時也從這一組找。
    /// 未指定時依來源與目標的資料夾名稱分組；來源資料夾名稱每次都不同（例如組建編號）時，由呼叫端指定固定名稱。
    /// 建立時即檢查名稱可當資料夾名稱使用。
    /// </summary>
    public sealed record BackupGroup
    {
        private static readonly char[] InvalidChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

        public BackupGroup(string name)
        {
            var trimmed = (name ?? "").Trim();
            if (trimmed.Length == 0)
            {
                throw new DomainException("備份分組名稱不可空白");
            }

            var index = trimmed.IndexOfAny(InvalidChars);
            if (index >= 0)
            {
                throw new DomainException($"備份分組名稱「{trimmed}」有無效符號「{trimmed[index]}」");
            }

            // Windows 會去掉資料夾名稱結尾的句點，「.」「..」更會指到別的資料夾。
            if (trimmed.EndsWith('.'))
            {
                throw new DomainException($"備份分組名稱「{trimmed}」不可以句點結尾");
            }

            名稱 = trimmed;
        }

        public string 名稱 { get; }
    }
}
