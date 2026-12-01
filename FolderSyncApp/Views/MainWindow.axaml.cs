using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace FolderSyncApp.Views
{
    public partial class MainWindow : Window
    {
        private readonly FolderSyncService _service = default!;
        private readonly AppSettingsProvider _settings = default!;
        private readonly AppSettingsService _settingsService = default!;
        private string _source => txtSource.Text ?? "";
        private string _dest => txtDest.Text ?? "";
        private bool _busy;
        private bool _closeConfirmed;
        private SyncMode _mode => cbType.SelectedItem is SyncMode mode ? mode : SyncMode.資料夾;

        /// <summary>
        /// 設計工具專用建構子，執行期請使用 DI 注入的多參數建構子。
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        public MainWindow(FolderSyncService service, AppSettingsProvider settings, AppSettingsService settingsService)
        {
            _service = service;
            _settings = settings;
            _settingsService = settingsService;

            InitializeComponent();
            cbType.ItemsSource = _service.GetSyncModes().ToList();
            cbType.SelectedItem = SyncMode.站台;
            RefreshFromSettings();
        }

        private void RefreshFromSettings()
        {
            txtSource.Text = _settings.Current.Source;
            txtDest.Text = _settings.Current.Dest;
        }

        // 路徑改了，清單（差異或備份紀錄）就不再對應目前路徑，清空以免還原或刪除到別組資料夾。
        private void TxtPath_TextChanged(object? sender, TextChangedEventArgs e)
        {
            ClearList();
        }

        private async void BtnSource_Click(object? sender, RoutedEventArgs e)
        {
            await txtSource.BindFolderDialogAsync();
        }

        private async void BtnDest_Click(object? sender, RoutedEventArgs e)
        {
            await txtDest.BindFolderDialogAsync();
        }

        private async void BtnCompare_Click(object? sender, RoutedEventArgs e)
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

        private async void BtnBackupList_Click(object? sender, RoutedEventArgs e)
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

        private async void BtnOverwrite_Click(object? sender, RoutedEventArgs e)
        {
            SetBusy(true);
            try
            {
                string source = _source, dest = _dest;
                SyncMode mode = _mode;
                // Progress 在 UI 執行緒建立，回報會自動切回 UI 執行緒更新狀態列。
                var progress = StatusProgress();
                var plan = await Task.Run(() => _service.PrepareUpdate(source, dest, progress));
                ShowStatus("");
                if (await ConfirmOverwriteAsync(plan, mode) == false)
                    return;

                await Task.Run(() => _service.ApplyAsync(plan, mode, progress));
                await Dialog.Alert(this, $"{mode}更新成功");
                await ShowCompareListAsync();
                ShowStatus($"{mode}更新完成：{plan.變更.Count} 個檔案");
            }
            catch (Exception ex)
            {
                ShowStatus("");
                await Dialog.Error(this, ex);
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

        private Progress<SyncProgress> StatusProgress()
        {
            return new Progress<SyncProgress>(p => ShowStatus(p.ToString()));
        }

        // 更新前列出「有差異但符合忽略規則」的檔案，讓使用者做最終確認。
        private Task<bool> ConfirmOverwriteAsync(UpdatePlan plan, SyncMode mode)
        {
            var skipped = plan.略過;
            var title = $"確定要執行{mode}更新嗎？共 {plan.變更.Count} 個檔案要更新。";
            var message = skipped.Count == 0
                ? $"{title}\n沒有符合忽略規則而略過的檔案。"
                : $"{title}\n以下 {skipped.Count} 個檔案符合忽略規則，更新時一律略過（不覆蓋、不刪除、不複製）：";
            var lines = skipped.Select(x => $"[{SkipAction(x.狀態)}] {x.相對路徑}");
            return Dialog.ConfirmList(this, $"{message}\n{IgnoreRulesText()}", lines);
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

        private async void BtnRestore_Click(object? sender, RoutedEventArgs e)
        {
            SetBusy(true);
            try
            {
                var selected = GetSelectedBackupFolders();
                string dest = _dest;
                SyncMode mode = _mode;
                var names = string.Join("、", selected.Select(x => x.備份名稱));
                if (await Dialog.Confirm(this, $"確定要將備份 {names} {mode}還原到\n{dest}\n嗎？") == false)
                    return;

                var progress = new Progress<SyncProgress>(p => ShowStatus(p.ToString()));
                await Task.Run(() => _service.RollbackAsync(selected, dest, mode, progress));
                ShowStatus($"{mode}還原完成：{names}");
                await Dialog.Alert(this, $"{mode}還原成功");
                await ShowCompareListAsync();
            }
            catch (Exception ex)
            {
                // 不重新列出：路徑失效時會再跳一次相同錯誤，清空讓使用者重新按「備份紀錄」。
                ShowStatus("");
                await Dialog.Error(this, ex);
                ClearList();
            }
            finally
            {
                SetBusy(false);
            }
        }

        // 作業無法中途取消，關閉只警告不擋死：誤按可取消，真的卡住仍能關；系統關機/登出與程式自行關閉不攔。
        // Closing 不能等待對話框結果，先取消這次關閉，使用者確認後再由程式關閉。
        private async void Window_Closing(object? sender, WindowClosingEventArgs e)
        {
            if (_busy == false || _closeConfirmed || e.IsProgrammatic || e.CloseReason != WindowCloseReason.WindowClosing)
                return;

            e.Cancel = true;
            if (await Dialog.Confirm(this, "作業進行中，強制關閉可能造成更新不完整、站台維持離線。\n確定要關閉嗎？"))
            {
                _closeConfirmed = true;
                Close();
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            Cursor = busy ? new Cursor(StandardCursorType.Wait) : Cursor.Default;
            foreach (var button in this.GetLogicalDescendants().OfType<Button>())
            {
                button.IsEnabled = !busy;
            }
        }

        private async void BtnDeleteBackup_Click(object? sender, RoutedEventArgs e)
        {
            SetBusy(true);
            try
            {
                var selected = GetSelectedBackupFolders();
                if (await Dialog.Confirm(this, "確定刪除備份紀錄嗎"))
                {
                    await Task.Run(() => _service.DeleteBackups(selected));
                    await Dialog.Alert(this, "刪除成功");
                }
                await ShowBackupListAsync();
            }
            catch (Exception ex)
            {
                // 不重新列出：路徑失效時會再跳一次相同錯誤，清空讓使用者重新按「備份紀錄」。
                await Dialog.Error(this, ex);
                ClearList();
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
            var progress = StatusProgress();
            try
            {
                ShowList(gvDiff, await Task.Run(() => _service.GetDiffFiles(source, dest, progress)));
            }
            catch (Exception ex)
            {
                await Dialog.Error(this, ex);
            }
            finally
            {
                ShowStatus("");
            }
        }

        private async Task ShowBackupListAsync()
        {
            string source = _source, dest = _dest;
            try
            {
                ShowList(gvBackup, await Task.Run(() => _service.GetBackupFolders(source, dest)));
            }
            catch (Exception ex)
            {
                await Dialog.Error(this, ex);
            }
        }

        // 只顯示一個表格；載入後預設選第一列，與 WinForms 版行為一致（還原/刪除直接作用於第一筆）。
        private void ShowList<T>(DataGrid grid, List<T> items)
        {
            ClearList();
            grid.ItemsSource = items;
            grid.IsVisible = true;
            if (items.Count > 0)
            {
                grid.SelectedIndex = 0;
            }
        }

        private void ClearList()
        {
            foreach (var grid in new[] { gvDiff, gvBackup })
            {
                grid.ItemsSource = null;
                grid.IsVisible = false;
            }
        }

        private List<BackupFolder> GetSelectedBackupFolders()
        {
            var grid = new[] { gvDiff, gvBackup }.FirstOrDefault(x => x.IsVisible);
            if (grid == null || grid.SelectedItems.Count == 0)
            {
                throw new DomainException("請選擇備份紀錄");
            }

            return grid.SelectedItems.OfType<BackupFolder>().ToList();
        }

        private async void BtnOpenSettings_Click(object? sender, RoutedEventArgs e)
        {
            var window = new AppSettingsWindow(_settingsService, _settings);
            if (await window.ShowDialog<bool>(this))
            {
                RefreshFromSettings();
            }
        }
    }
}
