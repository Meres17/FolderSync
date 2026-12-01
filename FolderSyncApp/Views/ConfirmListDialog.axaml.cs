using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;

namespace FolderSyncApp.Views
{
    /// <summary>
    /// 帶可捲動清單的確認視窗，用於清單可能很長的最終確認；說明與清單標籤可局部上色。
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

        public ConfirmListDialog(IEnumerable<Inline> message, IReadOnlyList<ConfirmLine> lines)
        {
            InitializeComponent();
            lblMessage.Inlines = new InlineCollection();
            lblMessage.Inlines.AddRange(message);
            lstLines.ItemsSource = lines;
            lstLines.IsVisible = lines.Count > 0;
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
