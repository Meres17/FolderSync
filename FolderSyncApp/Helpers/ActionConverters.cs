using Avalonia.Data.Converters;
using Avalonia.Media;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 差異清單「動作」欄的繫結轉換：比對狀態轉成動作文字與顏色，對應規則見 <see cref="PlanText.Action"/>。
    /// XAML 以 {x:Static h:ActionConverters.Text} 引用。
    /// </summary>
    public static class ActionConverters
    {
        public static readonly IValueConverter Text = new FuncValueConverter<CompareState, string>(state => PlanText.Action(state).Text);

        public static readonly IValueConverter Brush = new FuncValueConverter<CompareState, IBrush>(state => PlanText.Action(state).Brush);
    }
}
