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
            return Alert(owner, ErrorText.Of(ex));
        }

        /// <summary>套用更新階段的錯誤，會說明已自動還原；規則見 <see cref="ErrorText.OfUpdate"/>。</summary>
        public static Task UpdateError(Window owner, Exception ex)
        {
            return Alert(owner, ErrorText.OfUpdate(ex));
        }

        public static Task<bool> Confirm(Window owner, string text)
        {
            return ShowMessage(owner, text, withCancel: true);
        }

        /// <summary>確認可用備份復原的操作（還原）；說明可局部上色，「確定」用一般藍。</summary>
        public static Task<bool> Confirm(Window owner, IEnumerable<Inline> message)
        {
            return new MessageDialog(message, danger: false).ShowDialog<bool>(owner);
        }

        /// <summary>確認不可逆的操作（刪除備份）；「確定」為實心紅，紅色只留給不可逆，看到才會停下來。</summary>
        public static Task<bool> ConfirmDanger(Window owner, IEnumerable<Inline> message)
        {
            return new MessageDialog(message, danger: true).ShowDialog<bool>(owner);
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
