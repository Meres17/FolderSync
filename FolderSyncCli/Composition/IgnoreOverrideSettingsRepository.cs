using FolderSync.Domain.Repositories;

namespace FolderSyncCli.Composition
{
    /// <summary>
    /// 讀取設定後套上命令列指定的忽略清單；其餘設定（站台等待、保留份數）仍來自設定檔。
    /// CLI 不寫設定檔，Save 只是照介面轉給內層。
    /// </summary>
    internal sealed class IgnoreOverrideSettingsRepository : IAppSettingsRepository
    {
        private readonly IAppSettingsRepository _inner;
        private readonly IgnoreOverride _ignore;

        public IgnoreOverrideSettingsRepository(IAppSettingsRepository inner, IgnoreOverride ignore)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _ignore = ignore ?? throw new ArgumentNullException(nameof(ignore));
        }

        public AppSettings Load()
        {
            return _ignore.ApplyTo(_inner.Load());
        }

        public void Save(AppSettings settings)
        {
            _inner.Save(settings);
        }
    }
}
