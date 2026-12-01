using System.Globalization;

namespace FolderSync.Application.Services
{
    public class AppSettingsService
    {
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
            // 名稱格式由領域規則 IgnorePolicy 檢查，這裡只需建立一次讓它把關。
            _ = new IgnorePolicy(SplitLines(ignoreFiles), SplitLines(ignoreFolders));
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

        private static string[] SplitLines(string nameString)
        {
            // 去掉前後空白，否則「logs 」這類肉眼看不出的尾端空白會比對不到。
            return nameString.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}
