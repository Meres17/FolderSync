using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FolderSyncApp.Views
{
    /// <summary>
    /// 設定檔調整；以 ShowDialog&lt;bool&gt; 取得結果，儲存成功為 true。
    /// </summary>
    public partial class AppSettingsWindow : Window
    {
        private readonly AppSettingsService _service = default!;

        /// <summary>
        /// 設計工具專用建構子，執行期請使用注入服務的建構子。
        /// </summary>
        public AppSettingsWindow()
        {
            InitializeComponent();
        }

        public AppSettingsWindow(AppSettingsService service, AppSettingsProvider settings)
        {
            InitializeComponent();
            var appSettings = settings.Current;
            txtSource.Text = appSettings.Source;
            txtDest.Text = appSettings.Dest;
            txtIgnoreFolders.Text = string.Join(Environment.NewLine, appSettings.IgnoreFolders);
            txtIgnoreFiles.Text = string.Join(Environment.NewLine, appSettings.IgnoreFiles);
            txtSiteDelay.Text = appSettings.SiteDelay.ToString();
            _service = service;
        }

        private async void BtnSource_Click(object? sender, RoutedEventArgs e)
        {
            await txtSource.BindFolderDialogAsync();
        }

        private async void BtnDest_Click(object? sender, RoutedEventArgs e)
        {
            await txtDest.BindFolderDialogAsync();
        }

        private async void BtnSave_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                _service.Save(
                    txtSource.Text ?? "",
                    txtDest.Text ?? "",
                    txtIgnoreFolders.Text ?? "",
                    txtIgnoreFiles.Text ?? "",
                    txtSiteDelay.Text ?? "");
                await Dialog.Alert(this, "儲存成功");
                Close(true);
            }
            catch (Exception ex)
            {
                await Dialog.Error(this, ex);
            }
        }
    }
}
