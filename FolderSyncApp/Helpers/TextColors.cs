using Avalonia.Media;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 確認視窗文字的強調色，各確認視窗共用，同一種含意一律同色。
    /// </summary>
    public static class TextColors
    {
        /// <summary>不可逆或會遺失資料。</summary>
        public static readonly IBrush Danger = new SolidColorBrush(Color.Parse("#C92A2A"));

        /// <summary>需要留意、但不會遺失資料。</summary>
        public static readonly IBrush Warning = new SolidColorBrush(Color.Parse("#D9480F"));

        public static readonly IBrush Info = new SolidColorBrush(Color.Parse("#1971C2"));

        public static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#868E96"));
    }
}
