using System.Globalization;

namespace FolderSyncCli.Commands
{
    internal enum CliCommand
    {
        Plan,
        Apply,
        Rollback
    }

    /// <summary>
    /// 解析後的命令列參數。格式：&lt;指令&gt; --src &lt;來源&gt; --dest &lt;目標&gt; [選項]。
    /// </summary>
    internal sealed record CliOptions(CliCommand Command, string Source, string Dest, SyncMode Mode, bool NoDelete, string Backup, string? ConfigPath, BackupGroup? BackupGroup = null, SettingsOverride? Settings = null)
    {
        public const string LatestBackup = "latest";

        private const string SrcSwitch = "--src";
        private const string DestSwitch = "--dest";
        private const string ModeSwitch = "--mode";
        private const string NoDeleteSwitch = "--no-delete";
        private const string BackupSwitch = "--backup";
        private const string ConfigSwitch = "--config";
        private const string BackupGroupSwitch = "--backup-group";
        private const string IgnoreFilesSwitch = "--ignore-files";
        private const string IgnoreFoldersSwitch = "--ignore-folders";
        private const string SiteDelaySwitch = "--site-delay";
        private const string RetentionSwitch = "--retention";
        private const char IgnoreSeparator = ';';

        private static readonly string[] Flags = { NoDeleteSwitch };

        private static readonly Dictionary<CliCommand, string[]> Allowed = new()
        {
            [CliCommand.Plan] = new[] { SrcSwitch, DestSwitch, NoDeleteSwitch, ConfigSwitch, IgnoreFilesSwitch, IgnoreFoldersSwitch },
            [CliCommand.Apply] = new[] { SrcSwitch, DestSwitch, ModeSwitch, NoDeleteSwitch, ConfigSwitch, BackupGroupSwitch, IgnoreFilesSwitch, IgnoreFoldersSwitch, SiteDelaySwitch, RetentionSwitch },
            [CliCommand.Rollback] = new[] { SrcSwitch, DestSwitch, ModeSwitch, BackupSwitch, ConfigSwitch, BackupGroupSwitch, SiteDelaySwitch },
        };

        public const string Usage = """
            用法：
              FolderSyncCli plan     --src <來源> --dest <目標> [--no-delete]
              FolderSyncCli apply    --src <來源> --dest <目標> [--mode folder|site] [--no-delete] [--backup-group <名稱>]
              FolderSyncCli rollback --src <來源> --dest <目標> [--mode folder|site] [--backup latest|<備份名稱>] [--backup-group <名稱>]
            共用：--config <appsettings.json 路徑>，未指定時讀執行檔旁的 appsettings.json
            plan、apply 可加 --ignore-files "<檔名;檔名>"、--ignore-folders "<資料夾;資料夾>"：以分號分隔，給了就整個取代設定檔的該項清單
            apply、rollback 可加 --site-delay <毫秒>（站台離線後等待多久）；apply 可加 --retention <份數>（每組備份保留幾份，0 不限制）
            以上四個參數給了就取代設定檔的對應設定，全部都給就不需要設定檔
            --backup-group 指定備份分組名稱；來源資料夾名稱每次不同（例如組建編號）時使用，apply 與 rollback 要給同一個名稱
            plan 只列差異不動檔案；apply 預設會刪除目標多出的檔案，--no-delete 可關閉
            結束代碼：0 成功（含沒有差異）、1 執行失敗、2 參數錯誤
            FolderSyncCli --version 只輸出版號
            """;

        public static bool IsHelp(string arg)
        {
            return arg is "help" or "-h" or "--help" or "/?";
        }

        public static bool IsVersion(string arg)
        {
            return arg is "--version" or "-v";
        }

        public static CliOptions Parse(IReadOnlyList<string> args)
        {
            if (args.Count == 0)
                throw new CliArgumentException("缺少指令（plan／apply／rollback）");

            var command = ParseCommand(args[0]);
            var values = ParseSwitches(args.Skip(1).ToList(), Allowed[command]);
            return new CliOptions(
                command,
                RequirePath(values, SrcSwitch),
                RequirePath(values, DestSwitch),
                ParseMode(values.GetValueOrDefault(ModeSwitch, "folder")),
                values.ContainsKey(NoDeleteSwitch),
                values.GetValueOrDefault(BackupSwitch, LatestBackup),
                ParseConfig(values.GetValueOrDefault(ConfigSwitch)),
                ParseBackupGroup(values.GetValueOrDefault(BackupGroupSwitch)),
                ParseSettings(values));
        }

        private static CliCommand ParseCommand(string arg)
        {
            return arg.ToLowerInvariant() switch
            {
                "plan" => CliCommand.Plan,
                "apply" => CliCommand.Apply,
                "rollback" => CliCommand.Rollback,
                _ => throw new CliArgumentException($"不認得的指令：{arg}"),
            };
        }

        private static Dictionary<string, string> ParseSwitches(IReadOnlyList<string> args, string[] allowed)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < args.Count; i++)
            {
                var name = args[i];
                if (allowed.Contains(name, StringComparer.OrdinalIgnoreCase) == false)
                    throw new CliArgumentException($"此指令不支援參數：{name}");

                if (values.ContainsKey(name))
                    throw new CliArgumentException($"參數重複：{name}");

                values[name] = Flags.Contains(name, StringComparer.OrdinalIgnoreCase) ? "" : ReadValue(args, ++i, name);
            }

            return values;
        }

        private static string ReadValue(IReadOnlyList<string> args, int index, string name)
        {
            if (index >= args.Count || args[index].StartsWith("--"))
                throw new CliArgumentException($"參數缺少值：{name}");

            return args[index];
        }

        private static string RequirePath(Dictionary<string, string> values, string name)
        {
            if (values.TryGetValue(name, out var value) && string.IsNullOrWhiteSpace(value) == false)
                return Path.TrimEndingDirectorySeparator(Path.GetFullPath(value.Trim()));

            throw new CliArgumentException($"缺少必要參數：{name}");
        }

        private static SyncMode ParseMode(string value)
        {
            return value.ToLowerInvariant() switch
            {
                "folder" => SyncMode.資料夾,
                "site" => SyncMode.站台,
                _ => throw new CliArgumentException($"--mode 只接受 folder 或 site：{value}"),
            };
        }

        private static string? ParseConfig(string? value)
        {
            if (value == null)
                return null;

            var path = Path.GetFullPath(value);
            if (File.Exists(path))
                return path;

            throw new CliArgumentException($"找不到設定檔：{path}");
        }

        private static SettingsOverride? ParseSettings(Dictionary<string, string> values)
        {
            var result = new SettingsOverride(
                ParseIgnoreList(values, IgnoreFilesSwitch, items => new IgnorePolicy(items, Array.Empty<string>())),
                ParseIgnoreList(values, IgnoreFoldersSwitch, items => new IgnorePolicy(Array.Empty<string>(), items)),
                ParseCount(values, SiteDelaySwitch),
                ParseCount(values, RetentionSwitch));
            return result.IsEmpty ? null : result;
        }

        // 只收 0 以上的整數；沒給參數回傳 null（沿用設定檔）。
        private static int? ParseCount(Dictionary<string, string> values, string name)
        {
            if (values.TryGetValue(name, out var value) == false)
                return null;

            if (int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var result))
                return result;

            throw new CliArgumentException($"{name} 只接受 0 以上的整數：{value}");
        }

        // 沒給參數回傳 null（沿用設定檔）；名稱格式交給領域規則 IgnorePolicy 檢查，轉成參數錯誤。
        private static string[]? ParseIgnoreList(Dictionary<string, string> values, string name, Func<string[], IgnorePolicy> validate)
        {
            if (values.TryGetValue(name, out var value) == false)
                return null;

            var items = value.Split(IgnoreSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            try
            {
                _ = validate(items);
            }
            catch (DomainException ex)
            {
                throw new CliArgumentException($"{name}：{ex.Message}");
            }

            return items;
        }

        // 名稱規則由領域物件把關；在這裡轉成參數錯誤，對應結束代碼 2。
        private static BackupGroup? ParseBackupGroup(string? value)
        {
            if (value == null)
                return null;

            try
            {
                return new BackupGroup(value);
            }
            catch (DomainException ex)
            {
                throw new CliArgumentException($"{BackupGroupSwitch}：{ex.Message}");
            }
        }
    }
}
