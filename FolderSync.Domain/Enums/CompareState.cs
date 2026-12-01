namespace FolderSync.Domain.Enums
{
    public enum CompareState
    {
        不存在 = 0,
        新增檔案 = 1,
        刪除檔案 = 2,
        內容相同 = 3,
        內容不同 = 4
    }
}
