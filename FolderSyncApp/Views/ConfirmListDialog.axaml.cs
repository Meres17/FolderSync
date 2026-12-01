using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;

namespace FolderSyncApp.Views
{
    /// <summary>
    /// 更新前的最終確認：上方說明可局部上色，下方以頁籤切換「略過」與「變更」清單。
    /// </summary>
    public partial class ConfirmListDialog : Window
    {
        /// <summary>
        /// 設計工具專用建構子，執行期請使用帶訊息與清單的建構子。
        /// </summary>
        public ConfirmListDialog()
        {
            InitializeComponent();
        }

        public ConfirmListDialog(IEnumerable<Inline> message, IReadOnlyList<ConfirmLine> skipped, IReadOnlyList<ConfirmLine> changes)
        {
            InitializeComponent();
            lblMessage.Inlines = new InlineCollection();
            lblMessage.Inlines.AddRange(message);
            tabSkipped.Header = $"略過（{skipped.Count}）";
            lstSkipped.ItemsSource = skipped;
            tabChanges.Header = $"變更（{changes.Count}）";
            lstChanges.ItemsSource = changes;
        }

        private void BtnConfirm_Click(object? sender, RoutedEventArgs e)
        {
            Close(true);
        }

        private void BtnCancel_Click(object? sender, RoutedEventArgs e)
        {
            Close(false);
        }
    }
}
