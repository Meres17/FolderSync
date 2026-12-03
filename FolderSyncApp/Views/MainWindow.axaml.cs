using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using FolderSync.Composition;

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
            Title = $"{Title} {AppVersion.Current}";
            // 選項顯示畫面用語（站台更新／資料夾同步），值仍是 SyncMode
            cbType.ItemTemplate = new FuncDataTemplate<SyncMode>((mode, _) => new TextBlock { Text = Terms.ModeName(mode) });
            cbType.ItemsSource = _service.GetSyncModes().ToList();
            cbType.SelectedItem = SyncMode.站台;
            RefreshFromSettings();
        }

        private void RefreshFromSettings()
        {
            txtSource.SetPathText(_settings.Current.Source);
            txtDest.SetPathText(_settings.Current.Dest);
            _ = CheckFolderAsync(txtSource);
            _ = CheckFolderAsync(txtDest);
        }

        // 路徑改了，清單（差異或備份紀錄）就不再對應目前路徑，清空以免還原或刪除到別組資料夾。
        // 舊的「找不到資料夾」也不再成立，先隱藏，離開文字框時再重新檢查。
        private void TxtPath_TextChanged(object? sender, TextChangedEventArgs e)
        {
            ClearList();
            if (sender is TextBox txt)
            {
                SetMissing(txt, false);
            }
        }

        // 不在每次打字時檢查：網路路徑不存在時要等好幾秒，打一個字卡一次。
        private async void TxtPath_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (sender is TextBox txt)
            {
                await CheckFolderAsync(txt);
            }
        }

        // 在背景執行緒查詢避免凍結畫面；查完時內容已被改掉就不採用這次結果。
        // 空白不提示，由按鈕的檢查提醒「請選擇」。
        private async Task CheckFolderAsync(TextBox txt)
        {
            var path = txt.Text ?? "";
            if (string.IsNullOrWhiteSpace(path))
                return;

            var exists = await Task.Run(() => _service.FolderExists(path));
            if (txt.Text == path)
            {
                SetMissing(txt, exists == false);
            }
        }

        private void SetMissing(TextBox txt, bool missing)
        {
            var (label, title) = txt == txtSource ? (lblSource, Terms.SourceTitle) : (lblDest, Terms.DestTitle);
            label.Inlines = new InlineCollection();
            label.Inlines.AddRange(PathText.Label(title, txt.Text ?? "", missing));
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
            await RunBusyAsync(ShowCompareListAsync);
        }

        private async void BtnBackupList_Click(object? sender, RoutedEventArgs e)
        {
            await RunBusyAsync(ShowBackupListAsync);
        }

        private async void BtnOverwrite_Click(object? sender, RoutedEventArgs e)
        {
            await RunBusyAsync(OverwriteAsync);
        }

        private async Task OverwriteAsync()
        {
            // 只有套用階段失敗才會自動還原，錯誤訊息要分開說明。
            var applying = false;
            try
            {
                string source = _source, dest = _dest;
                SyncMode mode = _mode;
                // Progress 在 UI 執行緒建立，回報會自動切回 UI 執行緒更新狀態列。
                var progress = StatusProgress();
                var plan = await RunWorkAsync(() => _service.PrepareUpdate(source, dest, progress));
                ShowStatus(PlanText.Summary(plan));
                if (await ConfirmOverwriteAsync(plan, mode) == false)
                    return;

                applying = true;
                await RunSiteOfflineAsync(mode, () => _service.ApplyAsync(plan, mode, progress));
                applying = false;
                var backupName = await LatestBackupNameAsync(source, dest);
                await Dialog.Alert(this, ResultText.UpdateDone(plan, mode, backupName));
                await ShowCompareListAsync();
                ShowStatus(ResultText.UpdateStatus(plan, mode, backupName));
            }
            catch (Exception ex)
            {
                ShowStatus("");
                await (applying ? Dialog.UpdateError(this, ex) : Dialog.Error(this, ex));
            }
        }

        // 備份名稱只是附帶資訊，取不到（例如剛好被刪）不影響更新結果，省略即可。
        // 名稱以時間產生、由新到舊排序，剛完成的更新就是最新一筆。
        private async Task<string?> LatestBackupNameAsync(string source, string dest)
        {
            try
            {
                var backups = await Task.Run(() => _service.GetBackupFolders(source, dest));
                return backups.FirstOrDefault()?.備份名稱;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // 站台更新模式在套用與還原期間會讓網站暫停，顯示橫幅提醒；結束時不論成敗都收起（網站同樣在 finally 恢復上線）。
        private async Task RunSiteOfflineAsync(SyncMode mode, Func<Task> action)
        {
            bnrSiteOffline.IsVisible = mode == SyncMode.站台;
            try
            {
                await RunWorkAsync(action);
            }
            finally
            {
                bnrSiteOffline.IsVisible = false;
            }
        }

        // 背景作業：進度條只在執行期間顯示。等使用者確認（對話框開著）時不顯示，以免誤會已經開始。
        // 收到第一次進度回報前先來回跑動，按下去立刻看得出在處理。
        private async Task<T> RunWorkAsync<T>(Func<T> work)
        {
            ShowProgressBar(true);
            try
            {
                return await Task.Run(work);
            }
            finally
            {
                ShowProgressBar(false);
            }
        }

        private async Task RunWorkAsync(Func<Task> work)
        {
            ShowProgressBar(true);
            try
            {
                await Task.Run(work);
            }
            finally
            {
                ShowProgressBar(false);
            }
        }

        private void ShowProgressBar(bool visible)
        {
            pbProgress.IsVisible = visible;
            pbProgress.IsIndeterminate = true;
        }

        private void ShowStatus(string text)
        {
            lblStatus.Text = text;
        }

        // 總數為 0 的階段（掃描中、等待離線、讀取備份）沒有計數，進度條改為來回跑動。
        private Progress<SyncProgress> StatusProgress()
        {
            return new Progress<SyncProgress>(p =>
            {
                ShowStatus(p.ToString());
                pbProgress.IsIndeterminate = p.總數 == 0;
                pbProgress.Maximum = Math.Max(p.總數, 1);
                pbProgress.Value = p.已處理;
            });
        }

        // 更新前列出「有差異但符合忽略規則」的檔案，讓使用者做最終確認。
        private Task<bool> ConfirmOverwriteAsync(UpdatePlan plan, SyncMode mode)
        {
            return Dialog.ConfirmList(this, PlanText.ConfirmMessage(plan, mode, _settings.Current), PlanText.SkipLines(plan), PlanText.ChangeLines(plan));
        }

        private async void BtnRestore_Click(object? sender, RoutedEventArgs e)
        {
            await RunBusyAsync(RestoreAsync);
        }

        private async Task RestoreAsync()
        {
            try
            {
                var backup = GetSelectedBackupToRestore();
                string dest = _dest;
                SyncMode mode = _mode;
                var names = backup.備份名稱;
                if (await Dialog.Confirm(this, BackupText.RestoreConfirm(backup, ListedBackups(), mode, dest)) == false)
                    return;

                var progress = StatusProgress();
                await RunSiteOfflineAsync(mode, () => _service.RollbackAsync(backup, dest, mode, progress));
                ShowStatus($"還原完成：{names}");
                await Dialog.Alert(this, ResultText.RestoreDone(names, mode));
                await ShowCompareListAsync();
            }
            catch (Exception ex)
            {
                // 不重新列出：路徑失效時會再跳一次相同錯誤，清空讓使用者重新按「備份紀錄」。
                ShowStatus("");
                await Dialog.Error(this, ex);
                ClearList();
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

        // 執行期間鎖住所有按鈕並顯示等待游標；例外由各作業自行處理（錯誤後的畫面處置各不相同）。
        private async Task RunBusyAsync(Func<Task> action)
        {
            SetBusy(true);
            try
            {
                await action();
            }
            finally
            {
                SetBusy(false);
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
            UpdateBackupActions();
        }

        // 不能按時直接變灰，不用按了才跳錯；規則見 BackupActions。
        private void UpdateBackupActions()
        {
            var state = BackupActions.Evaluate(_busy, gvBackup.IsVisible, gvBackup.SelectedItems.Count);
            btnRestore.IsEnabled = state.CanRestore;
            btnDeleteBackup.IsEnabled = state.CanDelete;
        }

        private void GvBackup_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            UpdateBackupActions();
        }

        private async void BtnDeleteBackup_Click(object? sender, RoutedEventArgs e)
        {
            await RunBusyAsync(DeleteBackupAsync);
        }

        private async Task DeleteBackupAsync()
        {
            try
            {
                var selected = GetSelectedBackupFolders();
                if (await Dialog.ConfirmDanger(this, BackupText.DeleteConfirm(selected, ListedBackups())))
                {
                    await RunWorkAsync(() =>
                    {
                        _service.DeleteBackups(selected);
                        return Task.CompletedTask;
                    });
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
        }

        // 掃描可能很慢，卸載到背景執行緒避免凍結 UI；輸入先在 UI 執行緒擷取，避免跨緒存取控制項。
        private async Task ShowCompareListAsync()
        {
            string source = _source, dest = _dest;
            var progress = StatusProgress();
            try
            {
                var plan = await RunWorkAsync(() => _service.ScanPlan(source, dest, progress));
                ShowList(gvDiff, plan.變更.ToList());
                ShowStatus(PlanText.Summary(plan));
            }
            catch (Exception ex)
            {
                ShowStatus("");
                await Dialog.Error(this, ex);
            }
        }

        private async Task ShowBackupListAsync()
        {
            string source = _source, dest = _dest;
            try
            {
                ShowList(gvBackup, await RunWorkAsync(() => _service.GetBackupFolders(source, dest)));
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
            lblGuide.IsVisible = false;
            if (items.Count > 0)
            {
                grid.SelectedIndex = 0;
            }
            UpdateBackupActions();
        }

        private void ClearList()
        {
            foreach (var grid in new[] { gvDiff, gvBackup })
            {
                grid.ItemsSource = null;
                grid.IsVisible = false;
            }
            lblGuide.IsVisible = true;
            UpdateBackupActions();
        }

        private List<BackupFolder> GetSelectedBackupFolders()
        {
            // 按鈕只在備份紀錄有選取時可按，這裡保留防呆。
            if (gvBackup.IsVisible == false || gvBackup.SelectedItems.Count == 0)
            {
                throw new DomainException("請選擇備份紀錄");
            }

            return gvBackup.SelectedItems.OfType<BackupFolder>().ToList();
        }

        // 還原一次只能一個；按鈕已限單選（BackupActions），這裡保留防呆。
        private BackupFolder GetSelectedBackupToRestore()
        {
            var selected = GetSelectedBackupFolders();
            if (selected.Count > 1)
            {
                throw new DomainException("要還原的檔案只能選一個");
            }

            return selected[0];
        }

        // 目前清單上的全部備份，供確認視窗判斷選到的是不是最新一筆。
        private List<BackupFolder> ListedBackups()
        {
            return gvBackup.ItemsSource?.OfType<BackupFolder>().ToList() ?? new List<BackupFolder>();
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
