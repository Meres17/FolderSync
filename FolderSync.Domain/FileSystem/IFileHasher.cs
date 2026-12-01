namespace FolderSync.Domain.FileSystem
{
    /// <summary>
    /// 計算檔案內容的雜湊值，供比對兩側檔案內容是否相同。
    /// </summary>
    public interface IFileHasher
    {
        string Hash(string fullPath);
    }
}
