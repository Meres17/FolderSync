namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 錯誤對話框的文字：原訊息後面補一句下一步怎麼做。
    /// 自己丟的 DomainException 訊息已寫明處理方式，照原樣顯示；系統例外（權限、檔案占用等）的原文沒說下一步，才補上。
    /// </summary>
    public static class ErrorText
    {
        public const string AskOwner = "請把這個畫面截圖給負責人。";
        public const string NoPermission = "沒有寫入權限。請用系統管理員身分重新開啟本程式。";
        public const string FileInUse = "檔案可能正被其他程式使用。請關閉相關程式後再試一次。";
        public const string RolledBack = Terms.DestFolder + "已自動還原為更新前的狀態。";
        public const string RollbackFailed = "自動還原也失敗了，請按「備份紀錄」→「還原備份」，選最新一筆手動還原。";

        public static string Of(Exception ex)
        {
            return ex switch
            {
                DomainException => ex.Message,
                _ => $"{ex.Message}\n{NextStep(ex)}",
            };
        }

        /// <summary>
        /// 套用更新時的錯誤：套用失敗會自動用剛建立的備份還原（FolderSynchronizer.ApplyAsync），要讓使用者知道現行資料夾的狀態。
        /// 只能用在套用階段：比對、還原、刪除備份失敗時沒有自動還原這回事。
        /// </summary>
        public static string OfUpdate(Exception ex)
        {
            return ex switch
            {
                DomainException => ex.Message,
                AggregateException => $"{ex.Message}\n{RollbackFailed}",
                _ => $"{ex.Message}\n{RolledBack}{NextStep(ex)}",
            };
        }

        // 檔案占用的訊息本身已說明原因（資料夾模式另附改用站台更新的提示），不再補話以免與提示矛盾，只請使用者回報。
        private static string NextStep(Exception ex)
        {
            return ex switch
            {
                UnauthorizedAccessException => NoPermission,
                FileLockedException => AskOwner,
                IOException => FileInUse,
                _ => AskOwner,
            };
        }
    }
}
