using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 還原、刪除備份確認視窗的文字。備份名稱為 yyyyMMdd_HHmmss，字串排序即時間先後，不依賴清單順序。
    /// 「不是最新」「含最新」這類少見但嚴重的情況用紅色粗體，平常的確認不上色，避免稀釋警告。
    /// </summary>
    public static class BackupText
    {
        private const int MaxListed = 10;

        /// <summary>選到的不是最新備份時，先警告還原只回復該次更新，之後的變更不會回復。</summary>
        public static IReadOnlyList<Inline> RestoreConfirm(BackupFolder backup, IReadOnlyList<BackupFolder> all, SyncMode mode, string dest)
        {
            var result = new List<Inline>();
            var newer = all.Count(x => IsNewer(x, backup));
            if (newer > 0)
            {
                result.Add(Emphasis($"注意：這不是最新的備份，比它新的還有 {newer} 份，最新的是 {LatestName(new[] { backup }, all)}。"));
                result.Add(new LineBreak());
                result.Add(new Run("還原只會回復這次更新動過的檔案，之後更新的變更不會回復，站台可能新舊混雜。"));
                result.Add(new LineBreak());
                result.Add(new LineBreak());
            }

            result.Add(new Run("確定要將備份 "));
            result.Add(new Run(backup.備份名稱) { FontWeight = FontWeight.Bold });
            result.Add(new Run($" 還原到{Terms.DestFolder}"));
            result.Add(new LineBreak());
            result.Add(new Run(dest));
            result.Add(new LineBreak());
            result.Add(new Run($"嗎？{Terms.ModeNote(mode)}"));
            return result;
        }

        /// <summary>列出要刪除的備份（由新到舊，過多時截斷）；最新那筆標紅並另外提醒。</summary>
        public static IReadOnlyList<Inline> DeleteConfirm(IReadOnlyList<BackupFolder> selected, IReadOnlyList<BackupFolder> all)
        {
            var latest = LatestName(selected, all);
            var names = selected
                .Select(x => x.備份名稱)
                .OrderByDescending(x => x, StringComparer.Ordinal)
                .ToList();

            var result = new List<Inline> { new Run($"確定刪除以下 {names.Count} 筆備份紀錄嗎？") };
            foreach (var name in names.Take(MaxListed))
            {
                result.Add(new LineBreak());
                result.Add(name == latest ? Emphasis($"{name}（最新）") : new Run(name));
            }

            if (names.Count > MaxListed)
            {
                result.Add(new LineBreak());
                result.Add(new Run($"…等共 {names.Count} 筆"));
            }

            if (latest is not null && names.Contains(latest))
            {
                result.Add(new LineBreak());
                result.Add(new LineBreak());
                result.Add(Emphasis("注意：含最新的備份，刪除後就無法還原上次更新。"));
            }
            return result;
        }

        private static Run Emphasis(string text)
        {
            return new Run(text) { Foreground = TextColors.Danger, FontWeight = FontWeight.Bold };
        }

        private static string? LatestName(IReadOnlyList<BackupFolder> selected, IReadOnlyList<BackupFolder> all)
        {
            return all.Concat(selected).Select(x => x.備份名稱).Max(StringComparer.Ordinal);
        }

        private static bool IsNewer(BackupFolder candidate, BackupFolder backup)
        {
            return string.CompareOrdinal(candidate.備份名稱, backup.備份名稱) > 0;
        }
    }
}
