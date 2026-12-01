using FolderSyncForm.Extensions;
using FolderSyncForm.Helpers;

namespace FolderSyncForm.Forms
{
    public partial class FolderSyncForm : System.Windows.Forms.Form
    {
        private readonly FolderSyncService _service = default!;
        private readonly AppSettingsProvider _settings = default!;
        private readonly AppSettingsService _settingsService = default!;
        private string _source => txtSource.Text;
        private string _dest => txtDest.Text;
        private bool _busy;
        private SyncMode _mode =>cbType.SelectedItem is SyncMode mode ? mode : SyncMode.資料夾;

        /// <summary>
        /// 設計工具專用建構子，執行期請使用 DI 注入的多參數建構子。
        /// </summary>
        public FolderSyncForm()
        {
            InitializeComponent();
        }

        public FolderSyncForm(FolderSyncService service, AppSettingsProvider settings, AppSettingsService settingsService)
        {
            _service = service;
            _settings = settings;
            _settingsService = settingsService;

            InitializeComponent();
            cbType.DataSource = _service.GetSyncModes().ToList();
            cbType.SelectedItem = SyncMode.站台;
            RefreshFromSettings();
            FormTheme.Apply(this);
        }

        private void RefreshFromSettings()
        {
            txtSource.Text = _settings.Current.Source;
            txtDest.Text = _settings.Current.Dest;
        }

        // 路徑改了，清單（差異或備份紀錄）就不再對應目前路徑，清空以免還原或刪除到別組資料夾。
        private void txtPath_TextChanged(object sender, EventArgs e)
        {
            gv.DataSource = null;
        }

        private void btnSource_Click(object sender, EventArgs e)
        {
            txtSource.BindFolderDialog();
        }

        private void btnDest_Click(object sender, EventArgs e)
        {
            txtDest.BindFolderDialog();
        }

        private async void btnCompare_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                await ShowCompareListAsync();
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void btnBackupList_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                await ShowBackupListAsync();
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void btnOverwrite_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                string source = _source, dest = _dest;
                SyncMode mode = _mode;
                ShowStatus("掃描中…");
                var plan = await Task.Run(() => _service.PrepareUpdate(source, dest));
                if (ConfirmOverwrite(plan, mode) == false)
                {
                    ShowStatus("");
                    return;
                }

                // Progress 在 UI 執行緒建立，回報會自動切回 UI 執行緒更新狀態列。
                var progress = new Progress<SyncProgress>(p => ShowStatus(p.ToString()));
                await Task.Run(() => _service.ApplyAsync(plan, mode, progress));
                ShowStatus($"{mode}更新完成：{plan.變更.Count} 個檔案");
                Dialog.Alert($"{mode}更新成功");
                await ShowCompareListAsync();
            }
            catch (Exception ex)
            {
                ShowStatus("");
                Dialog.Error(ex);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void ShowStatus(string text)
        {
            lblStatus.Text = text;
        }

        // 更新前列出「有差異但符合忽略規則」的檔案，讓使用者做最終確認。
        private bool ConfirmOverwrite(UpdatePlan plan, SyncMode mode)
        {
            var skipped = plan.略過;
            var title = $"確定要執行{mode}更新嗎？共 {plan.變更.Count} 個檔案要更新。";
            var message = skipped.Count == 0
                ? $"{title}\n沒有符合忽略規則而略過的檔案。"
                : $"{title}\n以下 {skipped.Count} 個檔案符合忽略規則，更新時一律略過（不覆蓋、不刪除、不複製）：";
            var lines = skipped.Select(x => $"[{SkipAction(x.狀態)}] {x.相對路徑}");
            return Dialog.ConfirmList($"{message}\n{IgnoreRulesText()}", lines);
        }

        private string IgnoreRulesText()
        {
            var settings = _settings.Current;
            return $"忽略檔名：{string.Join("、", settings.IgnoreFiles)}\n忽略資料夾：{string.Join("、", settings.IgnoreFolders)}";
        }

        // 顯示略過後實際的處理結果，避免比對狀態（如「刪除檔案」）被誤讀成將執行的動作。
        private static string SkipAction(CompareState state)
        {
            return state switch
            {
                CompareState.新增檔案 => "不複製｜來源才有",
                CompareState.刪除檔案 => "不刪除｜目標才有",
                CompareState.內容不同 => "不覆蓋｜兩邊不同",
                _ => state.ToString(),
            };
        }

        private async void btnRestore_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                var selected = GetSelectedBackupFolders();
                if (selected.Count > 1)
                {
                    throw new DomainException("要還原的檔案只能選一個");
                }

                var backup = selected[0];
                string dest = _dest;
                SyncMode mode = _mode;
                var names = backup.備份名稱;
                if (Dialog.Confirm($"確定要將備份 {names} {mode}還原到\n{dest}\n嗎？") == false)
                    return;

                var progress = new Progress<SyncProgress>(p => ShowStatus(p.ToString()));
                await Task.Run(() => _service.RollbackAsync(backup, dest, mode, progress));
                ShowStatus($"{mode}還原完成：{names}");
                Dialog.Alert($"{mode}還原成功");
                await ShowCompareListAsync();
            }
            catch (Exception ex)
            {
                // 不重新列出：路徑失效時會再跳一次相同錯誤，清空讓使用者重新按「備份紀錄」。
                ShowStatus("");
                Dialog.Error(ex);
                gv.DataSource = null;
            }
            finally
            {
                SetBusy(false);
            }
        }

        // 作業無法中途取消，關閉只警告不擋死：誤按可取消，真的卡住仍能關；系統關機/登出不攔。
        private void FolderSyncForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = Dialog.Confirm("作業進行中，強制關閉可能造成更新不完整、站台維持離線。\n確定要關閉嗎？") == false;
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            foreach (Control control in Controls)
            {
                if (control is Button button)
                {
                    button.Enabled = !busy;
                }
            }
        }

        private async void btnDeleteBackup_Click(object sender, EventArgs e)
        {
            SetBusy(true);
            try
            {
                var selected = GetSelectedBackupFolders();
                if (Dialog.Confirm("確定刪除備份紀錄嗎"))
                {
                    await Task.Run(() => _service.DeleteBackups(selected));
                    Dialog.Alert("刪除成功");
                }
                await ShowBackupListAsync();
            }
            catch (Exception ex)
            {
                // 不重新列出：路徑失效時會再跳一次相同錯誤，清空讓使用者重新按「備份紀錄」。
                Dialog.Error(ex);
                gv.DataSource = null;
            }
            finally
            {
                SetBusy(false);
            }
        }

        // 掃描可能很慢，卸載到背景執行緒避免凍結 UI；輸入先在 UI 執行緒擷取，避免跨緒存取控制項。
        private async Task ShowCompareListAsync()
        {
            string source = _source, dest = _dest;
            try
            {
                gv.DataSource = await Task.Run(() => _service.GetDiffFiles(source, dest));
            }
            catch (Exception ex)
            {
                Dialog.Error(ex);
            }
        }

        private async Task ShowBackupListAsync()
        {
            string source = _source, dest = _dest;
            try
            {
                gv.DataSource = await Task.Run(() => _service.GetBackupFolders(source, dest));
            }
            catch (Exception ex)
            {
                Dialog.Error(ex);
            }
        }

        private List<BackupFolder> GetSelectedBackupFolders()
        {
            if (gv.SelectedRows.Count == 0)
            {
                throw new DomainException("請選擇備份紀錄");
            }

            return gv.SelectedRows
                .OfType<DataGridViewRow>()
                .Select(x => x.DataBoundItem)
                .OfType<BackupFolder>()
                .ToList();
        }

        private void btnOpenSettings_Click(object sender, EventArgs e)
        {
            using var form = new AppSettingsForm(_settingsService, _settings);
            if (form.ShowDialog() == DialogResult.OK)
            {
                RefreshFromSettings();
            }
        }
    }
}
