# Mello 桌面看板

Mello（My Trello，也取 *mellow* 悠閒之意）是一個 Trello 風格的本機便籤看板，可以釘在 Windows 桌面上當小工具使用。不用安裝，執行檔約 80 KB，執行時大約只佔 20–40 MB 記憶體。

## 執行
- 直接雙擊 `Mello.exe`（需要 .NET Framework 4.x，Windows 10/11 內建）。
- 想自己重新編譯：雙擊 `build.bat`，它會用 Windows 內建的 `csc.exe` 編譯 `Mello.cs`。
- 第一次執行時 Windows SmartScreen 可能會提示「未知的發行者」（unsigned），按「其他資訊 → 仍要執行」。

## 功能
| 功能 | 操作 |
|---|---|
| 類別（欄 / list） | 工具列「類別」、欄標題右鍵、最右邊「＋ 新增類別」；可以改名、改顏色、調整左右順序 |
| 新增便籤 | 「＋ 新便籤」、欄標題的 ＋、`Ctrl+N`，全域快速鍵 `Ctrl+Alt+N` |
| 編輯 | 雙擊便籤（標題、內容、類別、重要性、到期日、顏色、完成）；`Ctrl+Enter` 儲存 |
| 移動 / 排序 | 拖曳（drag & drop）到其他欄或同一欄的其他位置 |
| 快速操作 | 右鍵選單：完成、重要性、到期日捷徑、顏色、移到類別、複製、刪除 |
| 重要性（priority） | 低 / 一般 / 重要 / 緊急，顯示為左側色條和標籤 |
| 到期提醒（due reminder） | 到期前 N 分鐘（預設 60 分鐘）跳一次提醒，到期時再跳一次；可以按「10 分後 / 1 小時後」延後（snooze），也可以直接按「完成」。程式沒開時錯過的提醒，下次啟動時會補跳 |
| 篩選 / 排序 / 搜尋 | 全部、未完成、今天到期、已逾期、7 天內、重要；排序可選手動、到期日、重要性或建立時間 |
| 視窗模式 | **釘在桌面**：視窗一直待在最底層，按 Win+D 也不會被收起；**一般視窗**；**最上層**（always on top） |
| 主題（theme） | 預設（淺色柔和）、iOS（淺色）、暗色（午夜）、Winamp（深色經典）、Y2K（千禧銀），在「設定 → 主題」切換；看板背景色也可以自訂 |
| 外觀 | 透明度、欄寬、看板背景色都可以在「設定」調整 |
| 工作列／系統匣 | 工作列（taskbar）會顯示 Mello 圖示，點一下就能切回看板，按 ✕ 會最小化到工作列；也可以在「設定」關掉工作列圖示，改成只收到系統匣（tray）。`Ctrl+Alt+B` 可以叫出或隱藏看板；可設定開機自動啟動 |

## 資料與 Google 雲端備份
- 資料存在 exe 旁邊的 `data.json`（UTF-8 JSON），可攜，整個資料夾搬走就能用。
- **雲端備份**的原理：在「設定」把備份資料夾指到 **Google 雲端硬碟電腦版（Google Drive for desktop）** 的同步資料夾（例如 `G:\我的雲端硬碟`），程式會自動寫入：
  - `Mello\data.json`：最新版本
  - `Mello\history\data-YYYYMMDD.json`：每日快照，預設保留 30 天
  - 剩下的上傳工作交給 Google Drive 自己處理。
- 第一次執行時會自動偵測 Google 雲端硬碟，並詢問要不要啟用備份。
- **多台電腦同步**：啟動時如果雲端版本比本機新（而且是另一台電腦存的），會詢問要不要載入。如果兩台電腦同時都改過，另一台的版本會另存成 `history\conflict-*.json`，不會被直接覆蓋。
- 還原：「備份 → 從備份載入…」可以選最新版或任一個每日快照。載入前，本機資料會先另存成 `data.before-load-*.json`。

## 從 DeskBoard 升級
Mello 是 DeskBoard 改名後的版本。第一次啟動 `Mello.exe` 時會自動：
- 如果 `Mello` 資料夾裡沒有 `data.json`，就從同一層的 `DeskBoard\data.json` 複製一份過來；
- 把雲端備份資料夾裡的 `DeskBoard\` 改名成 `Mello\`；
- 把開機自動啟動的登錄項目（registry）從 DeskBoard 換成 Mello。

確認一切正常後，可以刪掉舊的 `DeskBoard` 資料夾。

## 版本
目前版本顯示在「設定」視窗左下角。版號採用語意化版本（SemVer）`MAJOR.MINOR.PATCH`：修正錯誤時進 PATCH，新增功能時進 MINOR，不相容的變更才進 MAJOR。每個版本在 git 都有對應的 tag（例如 `v1.1.0`），變更內容請看 [CHANGELOG.md](CHANGELOG.md)。

## 開發
- 原始碼只有一個檔案 `Mello.cs`，圖示是 `Mello.ico`（編譯時嵌入 exe）；版號定義在 `AppInfo.Version`，以及檔案開頭的 `AssemblyVersion`，使用 C# 5 語法，目標是 .NET Framework 4.x。
- `data.json` 是個人資料，已經列在 `.gitignore`，不會進到 git。
