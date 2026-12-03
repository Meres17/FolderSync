using Avalonia.Controls;
using Avalonia.Controls.Documents;

namespace FolderSyncApp.Helpers
{
    /// <summary>
    /// 對話框的統一入口；Avalonia 的對話框是非同步的，一律以 owner 視窗為父視窗顯示。
    /// </summary>
    public static class Dialog
    {
        public static Task Alert(Window owner, string text)
        {
            return ShowMessage(owner, text, withCancel: false);
        }

        public static Task Error(Window owner, Exception ex)
        {
            return Alert(owner, ex.Message);
        }

        public static Task<bool> Confirm(Window owner, string text)
        {
            return ShowMessage(owner, text, withCancel: true);
        }

        /// <summary>確認有風險的操作（還原、刪除）；「確定」為實心紅，提醒這是動手前最後一步。</summary>
        public static Task<bool> ConfirmDanger(Window owner, IEnumerable<Inline> message)
        {
            return new MessageDialog(message).ShowDialog<bool>(owner);
        }

        public static Task<bool> ConfirmList(Window owner, IEnumerable<Inline> message, IReadOnlyList<ConfirmLine> skipped, IReadOnlyList<ConfirmLine> changes)
        {
            return new ConfirmListDialog(message, skipped, changes).ShowDialog<bool>(owner);
        }

        private static Task<bool> ShowMessage(Window owner, string text, bool withCancel)
        {
            return new MessageDialog(text, withCancel).ShowDialog<bool>(owner);
        }
    }
}
