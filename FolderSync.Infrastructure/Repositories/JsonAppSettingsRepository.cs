using System.Text.Json;


namespace FolderSync.Infrastructure.Repositories
{
    public class JsonAppSettingsRepository : IAppSettingsRepository
    {
        private readonly string _path;

        public JsonAppSettingsRepository(string? path = null)
        {
            _path = path ?? AppPaths.SettingsFile;
        }

        /// <summary>
        /// 檔案不存在時回傳預設設定；存在卻讀不到或格式錯誤時拋出，
        /// 避免改用預設值後使用者自訂的忽略規則消失、或被下次儲存覆蓋掉。
        /// </summary>
        public AppSettings Load()
        {
            if (File.Exists(_path) == false)
                return new AppSettings();

            try
            {
                var text = File.ReadAllText(_path);
                return JsonSerializer.Deserialize(text, AppSettingsJsonContext.Default.AppSettings) ?? new AppSettings();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                throw new DomainException($"設定檔無法讀取或格式錯誤，請修正或刪除後重新設定：{_path}（{ex.Message}）");
            }
        }

        public void Save(AppSettings settings)
        {
            var text = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
            File.WriteAllText(_path, text);
        }
    }
}
