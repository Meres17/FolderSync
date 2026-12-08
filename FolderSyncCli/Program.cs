using System.Text;
using FolderSync.Composition;
using FolderSyncCli.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace FolderSyncCli
{
    internal static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 1 && CliOptions.IsVersion(args[0]))
            {
                Console.WriteLine(AppVersion.Current);
                return ExitCode.Success;
            }

            if (args.Length == 1 && CliOptions.IsHelp(args[0]))
            {
                Console.WriteLine($"FolderSyncCli {AppVersion.Current}");
                Console.WriteLine(CliOptions.Usage);
                return ExitCode.Success;
            }

            CliOptions options;
            try
            {
                options = CliOptions.Parse(args);
            }
            catch (CliArgumentException ex)
            {
                Console.Error.WriteLine($"參數錯誤：{ex.Message}");
                Console.Error.WriteLine(CliOptions.Usage);
                return ExitCode.ArgumentError;
            }

            using var provider = new ServiceCollection().AddFolderSyncCli(options.ConfigPath, options.BackupGroup, options.Settings).BuildServiceProvider();
            CliRunner runner;
            try
            {
                // 建立時就會讀設定檔，格式錯誤在這裡擋下。
                runner = provider.GetRequiredService<CliRunner>();
            }
            catch (DomainException ex)
            {
                Console.Error.WriteLine($"失敗：{ex.Message}");
                return ExitCode.Failure;
            }

            return await runner.RunAsync(options);
        }
    }
}
