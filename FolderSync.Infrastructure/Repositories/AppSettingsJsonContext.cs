using System.Text.Json.Serialization;

namespace FolderSync.Infrastructure.Repositories
{
    /// <summary>
    /// 編譯期產生 AppSettings 的序列化程式碼，不靠反射，出版時開 trimming 也不會被裁掉。
    /// </summary>
    [JsonSerializable(typeof(AppSettings))]
    internal partial class AppSettingsJsonContext : JsonSerializerContext
    {
    }
}
