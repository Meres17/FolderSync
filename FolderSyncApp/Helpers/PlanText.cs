using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 確認清單的一行：前綴標籤（上色）＋相對路徑。
    /// </summary>
    public sealed record ConfirmLine(string Tag, IBrush TagBrush, string Text);

    /// <summary>
    /// 把比對結果轉成畫面文字：狀態列摘要、更新確認視窗的說明與略過清單。
    /// </summary>
    public static class PlanText
    {
        private static readonly IBrush Danger = TextColors.Danger;
        private static readonly IBrush Warning = TextColors.Warning;
        private static readonly IBrush Info = TextColors.Info;
        private static readonly IBrush Muted = TextColors.Muted;

        public static string Summary(UpdatePlan plan)
        {
            var counts = plan.變更.Count == 0 ? "沒有需要更新的檔案" : Counts(plan.變更);
            return $"比對完成：{counts}，符合忽略規則略過 {plan.略過.Count}";
        }

        /// <summary>依動作分項計數，例：新增 1、覆蓋 2、刪除 0。</summary>
        public static string Counts(IReadOnlyList<FileStatus> changes)
        {
            return $"新增 {Count(changes, CompareState.新增檔案)}、覆蓋 {Count(changes, CompareState.內容不同)}、刪除 {Count(changes, CompareState.刪除檔案)}";
        }

        /// <summary>
        /// 比對狀態要對現行資料夾做的動作；差異清單與確認視窗共用，同一個檔案兩處說法、顏色一致。
        /// 刪除無法從現行資料夾直接復原（只能靠備份還原），用危險色。
        /// </summary>
        public static (string Text, IBrush Brush) Action(CompareState state)
        {
            return state switch
            {
                CompareState.新增檔案 => ("新增", Info),
                CompareState.內容不同 => ("覆蓋", Muted),
                CompareState.刪除檔案 => ("刪除", Danger),
                _ => (state.ToString(), Muted),
            };
        }

        public static IReadOnlyList<Inline> ConfirmMessage(UpdatePlan plan, SyncMode mode, AppSettings settings)
        {
            var result = new List<Inline>();
            result.AddRange(PathLines(plan, mode));
            result.AddRange(ChangeCountLines(plan));
            result.AddRange(SkipNoteLines(plan, settings));
            return result;
        }

        // 先講清楚從哪更新到哪：兩個資料夾填反時，最後一道關卡就在這裡。現行資料夾是會被改動的一邊，用危險色。
        private static IEnumerable<Inline> PathLines(UpdatePlan plan, SyncMode mode)
        {
            return new List<Inline>
            {
                new Run("確定要執行 "),
                new Run(Terms.ModeName(mode)) { FontWeight = FontWeight.Bold },
                new Run($" 嗎？{Terms.ModeNote(mode)}"),
                new LineBreak(),
                new Run($"{Terms.SourceFolder}：{plan.來源}"),
                new LineBreak(),
                new Run($"{Terms.DestFolder}：{plan.目標}") { FontWeight = FontWeight.Bold, Foreground = Danger },
                new LineBreak(),
            };
        }

        // 刪除只能靠備份還原，數量大於 0 就另起一行提醒。
        private static IEnumerable<Inline> ChangeCountLines(UpdatePlan plan)
        {
            var changes = plan.變更;
            var deleted = Count(changes, CompareState.刪除檔案);
            var result = new List<Inline>
            {
                new Run("共 "),
                new Run(changes.Count.ToString()) { FontWeight = FontWeight.Bold, Foreground = Danger },
                new Run($" 個檔案要更新：新增 {Count(changes, CompareState.新增檔案)}、覆蓋 {Count(changes, CompareState.內容不同)}、刪除 {deleted}。"),
                new LineBreak(),
            };
            if (deleted > 0)
            {
                result.Add(new Run($"注意：會刪除{Terms.DestFolder}中 {deleted} 個檔案（{Terms.SourceFolder}沒有的檔案）。") { FontWeight = FontWeight.Bold, Foreground = Danger });
                result.Add(new LineBreak());
            }
            return result;
        }

        private static IEnumerable<Inline> SkipNoteLines(UpdatePlan plan, AppSettings settings)
        {
            var skipped = plan.略過.Count;
            return new List<Inline>
            {
                skipped == 0
                    ? new Run("沒有符合忽略規則而略過的檔案。")
                    : new Run($"以下 {skipped} 個檔案符合忽略規則，更新時一律略過（不覆蓋、不刪除、不複製）：") { Foreground = Warning, FontWeight = FontWeight.Bold },
                new LineBreak(),
                new Run($"忽略檔名：{string.Join("、", settings.IgnoreFiles)}") { Foreground = Muted },
                new LineBreak(),
                new Run($"忽略資料夾：{string.Join("、", settings.IgnoreFolders)}") { Foreground = Muted },
                new LineBreak(),
                new Run("更新前會先備份，可用「還原備份」復原。") { Foreground = Muted },
            };
        }

        public static IReadOnlyList<ConfirmLine> SkipLines(UpdatePlan plan)
        {
            return plan.略過.Select(SkipLine).ToList();
        }

        public static IReadOnlyList<ConfirmLine> ChangeLines(UpdatePlan plan)
        {
            return plan.變更.Select(ChangeLine).ToList();
        }

        private static ConfirmLine ChangeLine(FileStatus file)
        {
            var (text, brush) = Action(file.狀態);
            return new ConfirmLine($"[{text}]", brush, file.相對路徑);
        }

        // 顯示略過後實際的處理結果，避免比對狀態（如「刪除檔案」）被誤讀成將執行的動作。
        // 不覆蓋＝兩邊設定檔不同卻不會更新，最需要注意，用警示色。
        private static ConfirmLine SkipLine(FileStatus file)
        {
            return file.狀態 switch
            {
                CompareState.內容不同 => new ConfirmLine("[不覆蓋｜兩邊不同]", Warning, file.相對路徑),
                CompareState.新增檔案 => new ConfirmLine($"[不複製｜{Terms.Source}才有]", Info, file.相對路徑),
                CompareState.刪除檔案 => new ConfirmLine($"[不刪除｜{Terms.Dest}才有]", Muted, file.相對路徑),
                _ => new ConfirmLine($"[{file.狀態}]", Muted, file.相對路徑),
            };
        }

        private static int Count(IReadOnlyList<FileStatus> changes, CompareState state)
        {
            return changes.Count(x => x.狀態 == state);
        }
    }
}
