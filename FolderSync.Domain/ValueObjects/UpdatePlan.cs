namespace FolderSync.Domain.ValueObjects
{
    /// <summary>
    /// 一次掃描得到的更新計畫：要同步的變更，以及符合忽略規則而略過的差異。
    /// </summary>
    public record UpdatePlan(string 來源, string 目標, IReadOnlyList<FileStatus> 變更, IReadOnlyList<FileStatus> 略過)
    {
        /// <summary>
        /// 去掉「刪除檔案」的變更：只複製新增與內容不同的檔案，目標多出的檔案保留不動。
        /// </summary>
        public UpdatePlan WithoutDeletes()
        {
            return this with { 變更 = 變更.Where(x => x.狀態 is CompareState.新增檔案 or CompareState.內容不同).ToList() };
        }
    }
}
