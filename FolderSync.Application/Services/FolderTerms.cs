namespace FolderSync.Application.Services
{
    /// <summary>
    /// 錯誤訊息裡對兩個資料夾與資料夾模式的稱呼。GUI 與 CLI 共用同一套服務，
    /// 但畫面用詞不同（GUI：新版／現行資料夾；CLI：對應 --src／--dest 的來源／目標），由各程式的組裝根提供。
    /// </summary>
    /// <param name="Source">來源資料夾的稱呼，含「資料夾」，例：來源資料夾。</param>
    /// <param name="Dest">目標資料夾的稱呼，含「資料夾」，例：目標資料夾。</param>
    /// <param name="FolderModeLockedHint">資料夾模式遇到檔案被占用時的提示（多半是把執行中的站台當資料夾更新）。</param>
    public record FolderTerms(string Source, string Dest, string FolderModeLockedHint)
    {
        /// <summary>未注入時的預設用詞，即 CLI 使用的說法。</summary>
        public static readonly FolderTerms Default = new("來源資料夾", "目標資料夾", "目標若是執行中的站台，請改用站台模式");
    }
}
