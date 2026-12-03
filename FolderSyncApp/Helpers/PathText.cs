using Avalonia.Controls.Documents;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 資料夾標籤後面補上縮短的路徑：文字框放不下長路徑時，最容易填錯的最後一層資料夾仍看得到。
    /// </summary>
    public static class PathText
    {
        // 只省略一層時縮短反而不比全文短，三層以內照原樣顯示。
        private const int KeepFullDepth = 3;

        /// <summary>
        /// 標籤＋縮短路徑；路徑空白時只顯示標籤。
        /// 一律顯示：文字框在拖動視窗後會捲回開頭，最後一層資料夾只有標籤一定看得到。
        /// 資料夾不存在時提示插在路徑前面：路徑長、視窗窄時尾端會被截掉，放後面可能看不到。
        /// </summary>
        public static IReadOnlyList<Inline> Label(string title, string path, bool missing)
        {
            var inlines = new List<Inline> { new Run(title) };
            var trimmed = path.Trim();
            if (trimmed.Length == 0)
                return inlines;

            inlines.Add(new Run(" — "));
            if (missing)
            {
                inlines.Add(new Run(Terms.FolderMissing));
            }
            inlines.Add(new Run(Short(trimmed)));
            return inlines;
        }

        /// <summary>
        /// 磁碟機＋...＋最後兩層資料夾（省略號同 Windows 用三個半形點）；三層以內照原樣顯示。
        /// 留兩層是因為最後一層常是 WebSite、wwwroot 這類各站共用的名稱，只看一層分不出是哪個站。
        /// </summary>
        public static string Short(string path)
        {
            var trimmed = path.Trim().TrimEnd('\\', '/');
            var root = Path.GetPathRoot(trimmed) ?? "";
            var segments = trimmed[root.Length..].Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length <= KeepFullDepth)
                return trimmed;

            return $"{root.TrimEnd('\\', '/')}\\...\\{segments[^2]}\\{segments[^1]}";
        }
    }
}
