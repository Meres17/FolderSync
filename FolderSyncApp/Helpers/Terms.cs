namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// GUI 畫面用語的單一來源：資料夾與模式的稱呼只在這裡定義，組合句由常數拼出，改名只改這裡。
    /// XAML 以 {x:Static h:Terms.xxx} 引用。
    /// </summary>
    public static class Terms
    {
        public const string Source = "新版";
        public const string Dest = "現行";
        public const string SourceFolder = Source + "資料夾";
        public const string DestFolder = Dest + "資料夾";

        // 括號內同為四字，兩列標籤後面補的路徑才會上下對齊。
        public const string SourceTitle = SourceFolder + "（複製來源）";
        public const string DestTitle = DestFolder + "（會被覆蓋）";

        public const string DefaultSourceTitle = "預設" + SourceTitle;
        public const string DefaultDestTitle = "預設" + DestTitle;

        public const string SourcePlaceholder = "新版程式解壓後的資料夾";
        public const string DestPlaceholder = "目前正在使用的資料夾，檔案會被覆蓋或刪除";
        public const string FolderMissing = "[找不到此資料夾] ";

        public const string SiteMode = "站台更新";
        public const string FolderMode = "資料夾同步";
        public const string ModeTip =
            SiteMode + "：更新前先讓網站暫停（放 app_offline），避免檔案被鎖，完成後自動恢復\n" +
            FolderMode + "：直接複製，不暫停網站";

        public const string SourceTimeHeader = Source + "修改時間";
        public const string DestTimeHeader = Dest + "修改時間";
        public const string DiffRowTip = SourceFolder + "：{0}\n" + DestFolder + "：{1}";

        // 兩顆步驟按鈕的名稱同為四字，置中顯示時 ① ② 才會上下對齊。
        public const string CompareButton = "① 預覽差異";
        public const string UpdateButton = "② 開始更新";

        public const string Guide =
            "操作步驟\n" +
            "1. 在上方填入「" + SourceFolder + "」與「" + DestFolder + "」，可按「瀏覽…」選取\n" +
            "2. 右側選擇「" + SiteMode + "」或「" + FolderMode + "」，滑鼠停在選單上可看說明\n" +
            "3. 按「" + CompareButton + "」，確認要新增、覆蓋、刪除的檔案\n" +
            "4. 按「" + UpdateButton + "」，在確認視窗核對兩個資料夾後按「確定更新」\n" +
            "更新前會自動備份；出問題時按「備份紀錄」→ 選一筆 →「還原備份」";

        /// <summary>錯誤訊息用語，由組裝根注入 Application 層。</summary>
        public static readonly FolderTerms Folders = new(SourceFolder, DestFolder, $"{DestFolder}若是執行中的站台，請改用「{SiteMode}」");

        public static string ModeName(SyncMode mode)
        {
            return mode switch
            {
                SyncMode.站台 => SiteMode,
                _ => FolderMode,
            };
        }

        /// <summary>站台更新模式套用與還原期間的橫幅：網站暫停中，關閉程式會讓網站停在離線。</summary>
        public const string SiteOfflineBanner = "網站暫停中：完成後會自動恢復，請勿關閉本程式";

        /// <summary>更新或還原完成後要使用者做的確認。</summary>
        public static string CheckAfter(SyncMode mode)
        {
            return mode switch
            {
                SyncMode.站台 => "開啟網站，確認畫面正常。",
                _ => $"確認{DestFolder}內容正確。",
            };
        }

        /// <summary>模式對站台的影響，接在更新或還原的確認句後面說明。</summary>
        public static string ModeNote(SyncMode mode)
        {
            return mode switch
            {
                SyncMode.站台 => "（執行期間網站會暫停）",
                _ => "（不暫停網站）",
            };
        }
    }
}
