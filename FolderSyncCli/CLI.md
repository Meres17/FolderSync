# FolderSyncCli 使用說明

`FolderSyncCli.exe` 是 FolderSync 的命令列版本，用途是在 CI／部署腳本中，把「新版輸出資料夾（來源）」的差異更新到「站台資料夾（目標）」，不必整包覆蓋。一般操作人員請用 GUI（`FolderSyncApp.exe`）。兩者分開交付，設定檔與備份各自放在自己的 exe 旁，彼此不共用。

- 單一 exe，已內含 .NET runtime，主機不必另裝 .NET。
- 只支援 Windows。
- 要在**目標資料夾所在的主機**（或能以檔案路徑存取目標的主機）上執行。

## 指令

```text
FolderSyncCli plan     --src <來源> --dest <目標> [--no-delete] [--ignore-files <清單>] [--ignore-folders <清單>] [--config <路徑>]
FolderSyncCli apply    --src <來源> --dest <目標> [--mode folder|site] [--no-delete] [--ignore-files <清單>] [--ignore-folders <清單>] [--site-delay <毫秒>] [--retention <份數>] [--backup-group <名稱>] [--config <路徑>]
FolderSyncCli rollback --src <來源> --dest <目標> [--mode folder|site] [--backup latest|<備份名稱>] [--site-delay <毫秒>] [--backup-group <名稱>] [--config <路徑>]
FolderSyncCli --help
FolderSyncCli --version
```

`--help` 第一行會顯示版號；`--version` 只輸出版號（例 `2026.12.8.1430`，格式為「年.月.日.時分」，即建置時間），可用來確認主機上裝的是哪一版。

| 指令 | 作用 | 會改檔案 |
|---|---|---|
| `plan` | 比對並列出差異，不動任何檔案（等同 GUI「預覽差異」） | 否 |
| `apply` | 比對後先備份、再更新目標（等同 GUI「更新」，但不會跳確認） | 是 |
| `rollback` | 用某一份備份把目標還原到該次更新前的狀態 | 是 |

### 參數

| 參數 | 適用 | 說明 |
|---|---|---|
| `--src` | 全部 | 來源資料夾（新版）。可用相對路徑，以執行時的工作目錄為準。`rollback` 只用它的資料夾名稱找備份，資料夾本身可以已不存在。 |
| `--dest` | 全部 | 目標資料夾（被更新的站台），必須存在。 |
| `--mode` | `apply`、`rollback` | `folder`（預設）：直接操作檔案。`site`：先在目標放 `App_offline.htm` 讓 IIS 站台離線、等 `SiteDelay` 毫秒後再操作，結束（含失敗）一律移除。 |
| `--no-delete` | `plan`、`apply` | 不刪除「目標有、來源沒有」的檔案。**未加時預設會刪除。** |
| `--ignore-files` | `plan`、`apply` | 忽略的檔名，以分號分隔並整個用引號包起來，例 `--ignore-files "web.config;*.pdb"`；可用 `*`、`?`。**給了就整個取代設定檔的 `IgnoreFiles`**，沒給則用設定檔的。只給 `";"` 表示不忽略任何檔案。 |
| `--ignore-folders` | `plan`、`apply` | 忽略的資料夾名稱，寫法同上，例 `--ignore-folders "logs;temp"`；不可含路徑或萬用字元。**給了就整個取代設定檔的 `IgnoreFolders`**，沒給則用設定檔的。 |
| `--site-delay` | `apply`、`rollback` | `--mode site` 放上 `App_offline.htm` 後等待的毫秒數，0 以上的整數，例 `--site-delay 5000`。給了就取代設定檔的 `SiteDelay`。 |
| `--retention` | `apply` | 每組備份保留的份數，0 以上的整數，`0` 表示不限制，例 `--retention 10`。給了就取代設定檔的 `RetentionCount`。 |
| `--backup` | `rollback` | `latest`（預設）＝名稱最新的一份；或指定備份資料夾名稱，例如 `20261201_103952`。 |
| `--backup-group` | `apply`、`rollback` | 備份分組名稱（例 `web-test`），不可含 `\ / : * ? " < >` 與直線符號、不可以句點結尾。未指定時依來源與目標的資料夾名稱分組。**來源資料夾名稱每次不同（例如組建編號）時務必指定**，`apply` 與 `rollback` 要給同一個名稱。 |
| `--config` | 全部 | 指定設定檔；未指定時讀 exe 旁的 `appsettings.json`。指定的檔案不存在會以參數錯誤結束。 |

指令與參數名稱不分大小寫；同一參數不可重複；指令不支援的參數會以參數錯誤結束（例如 `plan --mode`）。

## 結束代碼（exit code）

| 代碼 | 意義 |
|---|---|
| `0` | 成功，**包含「沒有需要更新的檔案」** |
| `1` | 執行失敗：資料夾不存在、找不到備份、設定檔讀不到或格式錯誤、檔案存取失敗、套用失敗等。錯誤訊息寫在 stderr，以 `失敗：` 開頭 |
| `2` | 參數錯誤：缺少必要參數、參數值不合法、不認得的指令。會一併印出用法 |

CI 只要判斷 exit code 是否為 0 即可。

## 比對規則

- 只看**檔案內容**，不看修改時間：兩側大小不同即視為不同；大小相同才計算 SHA256 比對。時間不同但內容相同的檔案不會被更新。
- 結果分三種：`新增檔案`（只有來源有）、`刪除檔案`（只有目標有）、`內容不同`。
- 符合忽略規則的檔案一律不動（不複製、不覆蓋、不刪除），在輸出中以 `[略過｜<狀態>]` 列出供確認。

## 設定檔（appsettings.json）

放在 `FolderSyncCli.exe` 旁（或以 `--config` 指定），與 GUI 的設定檔是不同份；可先用 GUI「設定檔」按鈕存好，再把 `appsettings.json` 複製過來。檔案不存在時使用下列預設值；檔案存在但讀不到或 JSON 格式錯誤時，**不會改用預設值**，直接以 exit code `1` 結束（訊息含設定檔路徑），避免自訂的忽略規則消失後誤動到該略過的檔案：

```json
{
  "IgnoreFiles": ["appsettings*.json", "web.config", "*App_offline.htm", "*.pdb"],
  "IgnoreFolders": ["logs"],
  "SiteDelay": 5000,
  "RetentionCount": 10
}
```

| 欄位 | 說明 |
|---|---|
| `IgnoreFiles` | 忽略的檔名，可用 `*`、`?` 萬用字元，比對檔名不分大小寫 |
| `IgnoreFolders` | 忽略的資料夾名稱，路徑中任何一層符合即忽略 |
| `SiteDelay` | `--mode site` 放上 `App_offline.htm` 後等待的毫秒數 |
| `RetentionCount` | 每組來源／目標保留的備份份數，超過時刪最舊的；`0` 表示不限制 |

`Source`、`Dest` 欄位只給 GUI 記住上次路徑，CLI 不讀。

設定檔的四個設定都可以改用參數寫在指令上（`--ignore-files`、`--ignore-folders`、`--site-delay`、`--retention`），適合每個站台規則不同的 CI；四個都給就完全不需要設定檔。各參數彼此獨立：有給的那一項**整個取代**設定檔（或預設值）的值，沒給的那一項照設定檔。忽略清單是取代不是追加，記得把仍要保留的項目寫回去，例如只寫 `--ignore-files "web.config"` 時，`appsettings*.json`、`*.pdb` 就會被更新到站台；`plan` 的 `[略過｜…]` 可用來確認實際生效的規則。

## 備份與還原

- `apply` 更新前，會把將被覆蓋、刪除的目標檔案與將新增的來源檔案備份到：
  `<exe 所在資料夾>\Backup\<來源資料夾名稱>_<目標資料夾名稱>\<yyyyMMdd_HHmmss>\`
- 套用中途失敗時會自動用剛建立的備份還原，並以 exit code `1` 結束。
- `rollback` 會還原被覆蓋、被刪除的檔案，並移除該次新增的檔案。
- 指定 `--backup-group <名稱>` 時改放在 `<exe 所在資料夾>\Backup\<名稱>\<yyyyMMdd_HHmmss>\`：同一個名稱的備份集中在一組、共用保留份數，`rollback` 也從這一組找，與來源資料夾叫什麼無關（`rollback` 仍須給 `--src`，但只檢查有填）。
- 未指定 `--backup-group` 時，備份依「來源與目標的**最後一層資料夾名稱**」分組：不同路徑但名稱相同的組合（例如兩個站台都叫 `wwwroot`）會共用同一組備份與保留份數，請避免。
- 操作紀錄寫在 `<exe 所在資料夾>\logs\foldersync.log`（`apply`、`rollback` 才會寫）。

## 輸出格式

輸出為 UTF-8 純文字，一行一筆：

```text
掃描中…
比對 0/1506（0%）
比對 151/1506（10%）
…
比對 1506/1506（100%）
來源：C:\build\output
目標：D:\sites\web
[新增檔案] b.txt
[刪除檔案] c.txt
[內容不同] bin\App.dll
[略過｜內容不同] web.config
共 3 個檔案要更新，1 個符合忽略規則略過
站台離線，等待 5 秒
備份 0/4（0%）
…
更新完成：D:\sites\web
```

- 進度：每個階段（比對、備份、更新、還原）開始時印一行，之後每跨過 10% 再印一行。
- 心跳：超過 30 秒沒有任何進度（例如網路磁碟卡住）時印出 `仍在處理：<最後進度>，已 N 秒無進度`，之後每 30 秒再印一次。看到心跳代表程式還在等 I/O，不是當掉；程式本身沒有逾時，需要的話由 CI 的工作逾時處理。

## 範例

先預覽，再更新（PowerShell）：

```powershell
$cli = "D:\tools\FolderSync\FolderSyncCli.exe"
& $cli plan --src "C:\build\output" --dest "D:\sites\web"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

& $cli apply --src "C:\build\output" --dest "D:\sites\web" --mode site
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
```

部署後發現問題，還原到這次更新前：

```powershell
& "D:\tools\FolderSync\FolderSyncCli.exe" rollback --src "C:\build\output" --dest "D:\sites\web" --mode site
```

Azure DevOps pipeline 步驟（在目標主機的 agent 上執行）：

```yaml
- task: PowerShell@2
  displayName: 差異更新站台
  timeoutInMinutes: 30
  inputs:
    targetType: inline
    script: |
      & "D:\tools\FolderSync\FolderSyncCli.exe" apply --src "$(Build.ArtifactStagingDirectory)\web" --dest "D:\sites\web" --mode site
      exit $LASTEXITCODE
```

Azure DevOps 發行管線（傳統式 Releases）：建置管線已把產物放到共用資料夾、資料夾名稱是組建編號時，在階段裡加一個「PowerShell」工作（類型選「內嵌」），貼上下列腳本並改最上面四行。原本「放 App_offline.htm → 複製檔案 → 還原 web.config → 刪 App_offline.htm」的工作都可以拿掉：離線由 `--mode site` 處理，`web.config` 預設在忽略清單內不會被覆蓋。

```powershell
$cli   = "D:\tools\FolderSyncCli\FolderSyncCli.exe"          # agent 主機上的 CLI 位置
$src   = "\\<主機>\<共用>\BuildVersion\$(Build.BuildNumber)"  # 建置產物，資料夾名稱為組建編號
$dest  = "\\<主機>\<共用>\Site"                             # 站台資料夾
$group = "<站台代號>"                                        # 備份分組，每個站台取一個固定名稱

& $cli apply --src $src --dest $dest --mode site --no-delete --backup-group $group
exit $LASTEXITCODE
```

- `--no-delete` 是為了維持「只覆蓋、不刪除站台多出的檔案」；要讓站台與產物完全一致就拿掉。
- 站台的規則與預設不同時，在 `apply` 那一行加參數即可，不必在 agent 上另放設定檔，例如 `--ignore-files "web.config;*App_offline.htm;*.pdb" --ignore-folders "logs" --site-delay 5000 --retention 10`（此例讓 `appsettings*.json` 也跟著產物更新）。
- 還原：另建一條手動觸發的發行管線，腳本最後兩行改成 `& $cli rollback --src $src --dest $dest --mode site --backup-group $group`。
- agent 的執行帳號要能讀寫 `$src`、`$dest`；備份與 log 寫在 agent 主機的 CLI 資料夾旁。

## 注意事項

- `apply` 不會詢問確認，且**預設會刪除**目標多出的檔案；不確定時先跑 `plan` 或加 `--no-delete`。
- 沒有鎖定機制：不要對同一個目標同時執行兩個 `apply`／`rollback`。
- 設定檔、`App_offline.htm`、`Backup`、`logs` 都以 exe 所在資料夾為準，與從哪個工作目錄呼叫無關。
