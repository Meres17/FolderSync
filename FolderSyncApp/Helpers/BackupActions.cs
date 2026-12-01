namespace FolderSyncApp.Helpers
{
    public readonly record struct BackupActionState(bool CanRestore, bool CanDelete);

    /// <summary>
    /// 「還原備份」「刪除備份」何時可按：只作用在備份紀錄清單選取的項目；
    /// 還原一次只能一份（多份會互相覆蓋），刪除可一次多份；忙碌中一律不可按。
    /// </summary>
    public static class BackupActions
    {
        public static BackupActionState Evaluate(bool busy, bool backupListVisible, int selectedCount)
        {
            var selected = busy == false && backupListVisible ? selectedCount : 0;
            return new BackupActionState(selected == 1, selected > 0);
        }
    }
}
