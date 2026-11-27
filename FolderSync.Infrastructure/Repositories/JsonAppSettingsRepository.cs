using System.Text.Json;


namespace FolderSync.Infrastructure.Repositories
{
    public class JsonAppSettingsRepository : IAppSettingsRepository
    {
        private const string FileName = "appsettings.json";
        private readonly string _path;

        public JsonAppSettingsRepository(string? path = null)
        {
            _path = path ?? Path.Combine(Directory.GetCurrentDirectory(), FileName);
        }

        public AppSettings Load()
        {
            try
            {
                var text = File.ReadAllText(_path);
                return JsonSerializer.Deserialize(text, AppSettingsJsonContext.Default.AppSettings) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            var text = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
            File.WriteAllText(_path, text);
        }
    }
}
