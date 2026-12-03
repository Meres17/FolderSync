namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 更新、還原完成後的訊息：做了什麼、備份叫什麼、接下來要確認什麼、出問題怎麼回復。
    /// 第一次用的人做完不知道下一步，訊息裡直接寫出來。
    /// </summary>
    public static class ResultText
    {
        private const int MaxListedNames = 3;

        /// <param name="backupName">這次更新建立的備份；取不到時為 null，省略該行。</param>
        public static string UpdateDone(UpdatePlan plan, SyncMode mode, string? backupName)
        {
            var lines = new List<string>
            {
                $"{Terms.ModeName(mode)}完成：共 {plan.變更.Count} 個檔案（{PlanText.Counts(plan.變更)}）",
            };
            if (backupName is not null)
            {
                lines.Add($"備份名稱：{backupName}");
            }
            lines.Add($"接下來：{Terms.CheckAfter(mode)}");
            lines.Add("有問題：按「備份紀錄」→ 選這筆 →「還原備份」，可回到更新前。");
            lines.AddRange(NotUpdatedLines(plan));
            return string.Join("\n", lines);
        }

        public static string UpdateStatus(UpdatePlan plan, SyncMode mode, string? backupName)
        {
            var status = $"{Terms.ModeName(mode)}完成：{plan.變更.Count} 個檔案";
            return backupName is null ? status : $"{status}，備份 {backupName}";
        }

        public static string RestoreDone(string backupName, SyncMode mode)
        {
            return $"還原完成：已回到備份 {backupName} 更新前的狀態。\n接下來：{Terms.CheckAfter(mode)}";
        }

        // 兩邊不同卻因忽略規則沒更新的檔案（多半是設定檔）：新版若加了設定，更新後容易出錯，完成時再提醒一次。
        private static IEnumerable<string> NotUpdatedLines(UpdatePlan plan)
        {
            var names = plan.略過.Where(x => x.狀態 == CompareState.內容不同).Select(x => x.相對路徑).ToList();
            if (names.Count == 0)
                return Array.Empty<string>();

            var listed = string.Join("、", names.Take(MaxListedNames));
            var subject = names.Count > MaxListedNames ? $"{listed} 等 {names.Count} 個檔案" : $"{listed} 共 {names.Count} 個檔案";
            return new[] { $"注意：{subject}兩邊不同但沒有更新，新版若有新增設定請手動補上。" };
        }
    }
}
