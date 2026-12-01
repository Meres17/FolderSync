using System.Globalization;

namespace FolderSync.Application.Services
{
    public class AppSettingsService
    {
        //無效字元
        private readonly char[] _invalidChars = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        //忽略檔名的無效字元（可用萬用字元 * ?）
        private readonly char[] _invalidFilePatternChars = new[] { '\\', '/', ':', '"', '<', '>', '|' };
        private readonly IAppSettingsRepository _repository;
        private readonly AppSettingsProvider _provider;
        private readonly IDirectoryProbe _directories;

        public AppSettingsService(IAppSettingsRepository repository, AppSettingsProvider provider, IDirectoryProbe directories)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _directories = directories ?? throw new ArgumentNullException(nameof(directories));
        }

        public void Save(string source, string dest, string ignoreFolders, string ignoreFiles, string siteDelayText)
        {
            ValidateDirectoryExists(source);
            ValidateDirectoryExists(dest);
            ValidateNoInvalidChars(ignoreFolders, _invalidChars);
            ValidateNoInvalidChars(ignoreFiles, _invalidFilePatternChars);
            var siteDelay = ParseSiteDelay(siteDelayText);

            var appSettings = BuildSettings(source, dest, ignoreFolders, ignoreFiles, siteDelay);
            _repository.Save(appSettings);
            _provider.Reload();
        }

        private AppSettings BuildSettings(string source, string dest, string ignoreFolders, string ignoreFiles, int siteDelay)
        {
            var appSettings = _repository.Load();
            appSettings.Source = source;
            appSettings.Dest = dest;
            appSettings.IgnoreFolders = SplitLines(ignoreFolders);
            appSettings.IgnoreFiles = SplitLines(ignoreFiles);
            appSettings.SiteDelay = siteDelay;
            return appSettings;
        }

        // 只收 0 以上的整數毫秒；以前非數字會默默存成 0，站台模式就完全不等待。
        private static int ParseSiteDelay(string text)
        {
            if (int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var siteDelay))
                return siteDelay;

            throw new DomainException($"站台延遲只能填數字（毫秒）：「{text}」");
        }

        private void ValidateDirectoryExists(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (_directories.Exists(path))
            {
                return;
            }

            throw new DomainException($"資料夾不存在或路徑無效：{path}");
        }

        private static void ValidateNoInvalidChars(string nameString, char[] invalidChars)
        {
            string[] names = SplitLines(nameString);

            foreach (var invalidChar in invalidChars)
            {
                foreach (var name in names)
                {
                    if (name.Contains(invalidChar))
                    {
                        throw new DomainException($"「{name}」有無效符號「{invalidChar}」");
                    }
                }
            }
        }

        private static string[] SplitLines(string nameString)
        {
            // 去掉前後空白，否則「logs 」這類肉眼看不出的尾端空白會比對不到。
            return nameString.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}
