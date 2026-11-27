using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FolderSyncApp.Views
{
    /// <summary>
    /// 提示／確認視窗；以 ShowDialog&lt;bool&gt; 取得結果，按「確定」為 true，取消或關閉為 false。
    /// </summary>
    public partial class MessageDialog : Window
    {
        /// <summary>
        /// 設計工具專用建構子，執行期請使用帶訊息的建構子。
        /// </summary>
        public MessageDialog()
        {
            InitializeComponent();
        }

        public MessageDialog(string message, bool withCancel)
        {
            InitializeComponent();
            lblMessage.Text = message;
            btnCancel.IsVisible = withCancel;
        }

        private void BtnOK_Click(object? sender, RoutedEventArgs e)
        {
            Close(true);
        }

        private void BtnCancel_Click(object? sender, RoutedEventArgs e)
        {
            Close(false);
        }
    }
}
