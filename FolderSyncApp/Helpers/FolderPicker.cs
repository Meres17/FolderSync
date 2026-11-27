using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace FolderSyncApp.Helpers
{
    public static class FolderPicker
    {
        /// <summary>
        /// 開啟選擇資料夾對話框，選了就寫回文字框；取消則不變。
        /// </summary>
        public static async Task BindFolderDialogAsync(this TextBox txt)
        {
            var topLevel = TopLevel.GetTopLevel(txt);
            if (topLevel == null)
                return;

            var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions());
            var path = folders.FirstOrDefault()?.TryGetLocalPath();
            if (path != null)
            {
                txt.Text = path;
            }
        }
    }
}
