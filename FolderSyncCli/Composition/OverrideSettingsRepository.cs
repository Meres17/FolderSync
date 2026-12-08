using FolderSync.Domain.Repositories;

namespace FolderSyncCli.Composition
{
    /// <summary>
    /// 讀取設定檔後套上命令列指定的設定；命令列沒給的項目仍來自設定檔（或預設值）。
    /// CLI 不寫設定檔，Save 只是照介面轉給內層。
    /// </summary>
    internal sealed class OverrideSettingsRepository : IAppSettingsRepository
    {
        private readonly IAppSettingsRepository _inner;
        private readonly SettingsOverride _override;

        public OverrideSettingsRepository(IAppSettingsRepository inner, SettingsOverride settingsOverride)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _override = settingsOverride ?? throw new ArgumentNullException(nameof(settingsOverride));
        }

        public AppSettings Load()
        {
            return _override.ApplyTo(_inner.Load());
        }

        public void Save(AppSettings settings)
        {
            _inner.Save(settings);
        }
    }
}
