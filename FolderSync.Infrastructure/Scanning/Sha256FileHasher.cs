using System.Security.Cryptography;

namespace FolderSync.Infrastructure.Scanning
{
    /// <summary>
    /// 以 SHA256 串流計算檔案雜湊，不整個載入記憶體；允許檔案同時被其他程式開啟（例如站台正在讀取）。
    /// </summary>
    public class Sha256FileHasher : IFileHasher
    {
        private const int BufferSize = 81920;

        public string Hash(string fullPath)
        {
            using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, BufferSize, FileOptions.SequentialScan);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
    }
}
