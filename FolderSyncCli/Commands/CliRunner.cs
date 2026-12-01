namespace FolderSyncCli.Commands
{
    /// <summary>
    /// 依指令呼叫應用服務並輸出結果；只做流程分派，比對、備份、套用與還原沿用 FolderSyncService。
    /// </summary>
    internal sealed class CliRunner
    {
        private readonly FolderSyncService _service;
        private readonly TextWriter _output;
        private readonly TextWriter _error;

        public CliRunner(FolderSyncService service, TextWriter output, TextWriter error)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _error = error ?? throw new ArgumentNullException(nameof(error));
        }

        public async Task<int> RunAsync(CliOptions options)
        {
            // 整個指令共用一個進度輸出，心跳計時器在指令結束時一併停止。
            using var progress = new ConsoleProgress(_output);
            try
            {
                return options.Command switch
                {
                    CliCommand.Plan => Plan(options, progress),
                    CliCommand.Apply => await ApplyAsync(options, progress),
                    CliCommand.Rollback => await RollbackAsync(options, progress),
                    _ => throw new NotSupportedException($"不支援的指令：{options.Command}"),
                };
            }
            catch (DomainException ex)
            {
                _error.WriteLine($"失敗：{ex.Message}");
                return ExitCode.Failure;
            }
            catch (Exception ex)
            {
                _error.WriteLine($"失敗：{ex}");
                return ExitCode.Failure;
            }
        }

        private int Plan(CliOptions options, ConsoleProgress progress)
        {
            WritePlan(Scan(options, progress));
            return ExitCode.Success;
        }

        private async Task<int> ApplyAsync(CliOptions options, ConsoleProgress progress)
        {
            var plan = Scan(options, progress);
            WritePlan(plan);
            if (plan.變更.Count == 0)
                return ExitCode.Success;

            await _service.ApplyAsync(plan, options.Mode, progress);
            _output.WriteLine($"更新完成：{plan.目標}");
            return ExitCode.Success;
        }

        private async Task<int> RollbackAsync(CliOptions options, ConsoleProgress progress)
        {
            var backup = SelectBackup(_service.GetBackupFolders(options.Source, options.Dest), options.Backup);
            _output.WriteLine($"還原備份：{backup.備份名稱}");
            await _service.RollbackAsync(new[] { backup }, options.Dest, options.Mode, progress);
            _output.WriteLine($"還原完成：{options.Dest}");
            return ExitCode.Success;
        }

        private UpdatePlan Scan(CliOptions options, ConsoleProgress progress)
        {
            var plan = _service.ScanPlan(options.Source, options.Dest, progress);
            return options.NoDelete ? plan.WithoutDeletes() : plan;
        }

        private void WritePlan(UpdatePlan plan)
        {
            _output.WriteLine($"來源：{plan.來源}");
            _output.WriteLine($"目標：{plan.目標}");
            foreach (var file in plan.變更)
            {
                _output.WriteLine($"[{file.狀態}] {file.相對路徑}");
            }
            foreach (var file in plan.略過)
            {
                _output.WriteLine($"[略過｜{file.狀態}] {file.相對路徑}");
            }
            _output.WriteLine(plan.變更.Count == 0
                ? "沒有需要更新的檔案"
                : $"共 {plan.變更.Count} 個檔案要更新，{plan.略過.Count} 個符合忽略規則略過");
        }

        private static BackupFolder SelectBackup(IReadOnlyList<BackupFolder> backups, string name)
        {
            var backup = name == CliOptions.LatestBackup
                ? backups.MaxBy(x => x.備份名稱, StringComparer.Ordinal)
                : backups.FirstOrDefault(x => x.備份名稱 == name);
            return backup ?? throw new DomainException(name == CliOptions.LatestBackup ? "找不到任何備份" : $"找不到備份：{name}");
        }
    }
}
