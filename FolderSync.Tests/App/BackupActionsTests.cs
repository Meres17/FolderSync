using FolderSyncApp.Helpers;

namespace FolderSync.Tests.App
{
    public class BackupActionsTests
    {
        [Theory]
        [InlineData(false, true, 1, true, true)]
        [InlineData(false, true, 2, false, true)]
        [InlineData(false, true, 3, false, true)]
        [InlineData(false, true, 0, false, false)]
        public void Evaluate_顯示備份紀錄_還原限單選且刪除可複選(bool busy, bool visible, int selected, bool canRestore, bool canDelete)
        {
            // act
            var result = BackupActions.Evaluate(busy, visible, selected);

            // assert
            Assert.Equal(new BackupActionState(canRestore, canDelete), result);
        }

        [Theory]
        [InlineData(false, false, 1)]
        [InlineData(true, true, 1)]
        [InlineData(true, true, 2)]
        public void Evaluate_未顯示備份紀錄或忙碌中_兩者皆不可按(bool busy, bool visible, int selected)
        {
            // act
            var result = BackupActions.Evaluate(busy, visible, selected);

            // assert
            Assert.Equal(new BackupActionState(false, false), result);
        }
    }
}
