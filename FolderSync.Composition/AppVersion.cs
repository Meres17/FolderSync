using System.Reflection;

namespace FolderSync.Composition
{
    /// <summary>
    /// 執行中程式的版號，來源為 Directory.Build.props 的 Version。
    /// 單檔出版時 Assembly.Location 是空字串、讀不到檔案版本，所以改讀組件上的 InformationalVersion。
    /// </summary>
    public static class AppVersion
    {
        public static string Current { get; } = Read();

        private static string Read()
        {
            var version = Assembly.GetEntryAssembly()?
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion ?? "";
            return WithoutSourceRevision(version);
        }

        // SDK 會在版號後附加「+commit 雜湊」，顯示時只取 + 前面。
        internal static string WithoutSourceRevision(string version)
        {
            var plus = version.IndexOf('+');
            return plus < 0 ? version : version[..plus];
        }
    }
}
