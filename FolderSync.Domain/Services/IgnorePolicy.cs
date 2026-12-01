using System.IO.Enumeration;

namespace FolderSync.Domain.Services
{
    /// <summary>
    /// 判斷檔案是否應被忽略（不納入比對）的領域規則。
    /// 建立時即檢查名稱格式，不論設定來自畫面或手改的設定檔都擋得下。
    /// </summary>
    public class IgnorePolicy
    {
        // 資料夾名稱不可含路徑或萬用字元；檔名可用萬用字元 * ?
        private static readonly char[] InvalidFolderChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        private static readonly char[] InvalidFilePatternChars = { '\\', '/', ':', '"', '<', '>', '|' };

        private readonly string[] _ignoreFiles;
        private readonly string[] _ignoreFolders;

        public IgnorePolicy(string[] ignoreFiles, string[] ignoreFolders)
        {
            _ignoreFiles = ignoreFiles ?? Array.Empty<string>();
            _ignoreFolders = ignoreFolders ?? Array.Empty<string>();
            RequireNoInvalidChars(_ignoreFolders, InvalidFolderChars);
            RequireNoInvalidChars(_ignoreFiles, InvalidFilePatternChars);
        }

        public static IgnorePolicy From(AppSettings settings)
        {
            return new IgnorePolicy(settings.IgnoreFiles, settings.IgnoreFolders);
        }

        public bool ShouldIgnore(string relativePath)
        {
            return IsIgnoredFile(relativePath) || IsUnderIgnoredFolder(relativePath);
        }

        private bool IsIgnoredFile(string relativePath)
        {
            var fileName = Path.GetFileName(relativePath);
            return _ignoreFiles.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, fileName, ignoreCase: true));
        }

        private bool IsUnderIgnoredFolder(string relativePath)
        {
            var directory = Path.GetDirectoryName(relativePath);
            if (string.IsNullOrEmpty(directory))
            {
                return false;
            }

            var segments = directory.Split(Path.DirectorySeparatorChar);
            return _ignoreFolders.Any(folder => segments.Contains(folder, StringComparer.InvariantCultureIgnoreCase));
        }

        private static void RequireNoInvalidChars(string[] names, char[] invalidChars)
        {
            foreach (var invalidChar in invalidChars)
            {
                var name = names.FirstOrDefault(x => x.Contains(invalidChar));
                if (name != null)
                {
                    throw new DomainException($"「{name}」有無效符號「{invalidChar}」");
                }
            }
        }
    }
}
