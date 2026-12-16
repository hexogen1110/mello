// Mello 桌面看板 —— 輕量本機 Trello 風格便籤
// 目標：.NET Framework 4.x（Windows 內建），C# 5 語法，用內建 csc.exe 即可編譯。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Mello")]
[assembly: System.Reflection.AssemblyVersion("1.5.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.5.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.5.0")]

namespace Mello
{
    // ================================================================ 資料模型
    public class Note
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public string Category { get; set; }
        public string Due { get; set; }          // "yyyy-MM-dd HH:mm" 或 null
        public int Priority { get; set; }         // 0 低 / 1 一般 / 2 重要 / 3 緊急
        public string Color { get; set; }         // "#RRGGBB"
        public bool Done { get; set; }
        public int Order { get; set; }
        public string Created { get; set; }
        public string Updated { get; set; }
        public bool RemindedPre { get; set; }
        public bool RemindedDue { get; set; }
        public string SnoozeUntil { get; set; }
        public List<CheckItem> Checklist { get; set; }   // 檢查清單（子項目）
        public string Assignee { get; set; }     // 負責人
        public string StartedAt { get; set; }    // 進入進行中類別的日期 yyyy-MM-dd
        public bool Archived { get; set; }       // 已封存（不顯示在看板上）
        public string ArchivedAt { get; set; }
        public Note()
        {
            Id = Guid.NewGuid().ToString("N"); Title = ""; Body = ""; Priority = 1;
            Color = Theme.Current.Palette[0]; Created = U.NowStr(); Updated = Created;
        }
        public Note Clone() { return (Note)MemberwiseClone(); }
    }

    public class CheckItem
    {
        public string Text { get; set; }
        public bool Done { get; set; }
    }

    public class Category
    {
        public int Limit { get; set; }   // 數量上限（WIP limit），0 = 不限
        public string Name { get; set; }
        public string Color { get; set; }
    }

    public class Settings
    {
        public string BackupDir { get; set; }
        public bool AutoBackup { get; set; }
        public int KeepDays { get; set; }
        public int RemindBeforeMin { get; set; }
        public string PinMode { get; set; }       // desktop / normal / top
        public int Opacity { get; set; }
        public int ColumnWidth { get; set; }
        public bool ShowDone { get; set; }
        public bool AskedBackup { get; set; }
        public bool TaskbarIcon { get; set; }   // 在工作列顯示圖示
        public string Language { get; set; }    // "en"（預設）或 "zh-TW"
        public string DoneList { get; set; }    // 完成類別：卡片拖進來時，檢查清單全部打勾
        public string InProgressList { get; set; }   // 進行中類別：卡片進來時自動指派給自己並標上日期
        public string MyName { get; set; }      // 自動指派用的名字（空白＝Windows 使用者名稱）
        public bool AutoArchive { get; set; }   // 每週五下午自動封存完成類別
        public string LastArchiveAt { get; set; }
        public string BoardColor { get; set; }   // null = 使用主題預設
        public string Theme { get; set; }
        public string Filter { get; set; }
        public string Sort { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public Settings()
        {
            AutoBackup = true; KeepDays = 30; RemindBeforeMin = 60; PinMode = "desktop"; Opacity = 100;
            ColumnWidth = 250; ShowDone = true; TaskbarIcon = true; Language = "en"; AutoArchive = true; BoardColor = null; Theme = "default"; Filter = "all"; Sort = "manual";
            X = -1; Y = -1;
        }
    }

    public class AppData
    {
        public int Version { get; set; }
        public string SavedAt { get; set; }
        public string SavedBy { get; set; }
        public List<Category> Categories { get; set; }
        public List<Note> Notes { get; set; }
        public Settings Settings { get; set; }
    }

    // ================================================================ 工具
    public static class AppInfo
    {
        public const string Version = "1.5.0";   // 語意化版號 (SemVer)：MAJOR.MINOR.PATCH
    }

    public static class U
    {
        // ---- 語系：程式內的字串以繁體中文為 key，英文從表格查
        public static string Lang = "en";             // "en" / "zh-TW"
        public static string T(string zh)
        {
            if (Lang == "zh-TW" || zh == null) return zh;
            string en;
            return En.TryGetValue(zh, out en) ? en : zh;
        }
        static readonly CultureInfo CulZh = new CultureInfo("zh-TW"), CulEn = new CultureInfo("en-US");
        public static CultureInfo Cul { get { return Lang == "zh-TW" ? CulZh : CulEn; } }
        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "低", "Low" },
            { "一般", "Normal" },
            { "重要", "High" },
            { "緊急", "Urgent" },
            { "到期 ", "Due " },
            { "已逾期 ", "Overdue " },
            { "剩 ", "In " },
            { " 分", "m" },
            { " 小時", "h" },
            { " 天", "d" },
            { "確定", "OK" },
            { "取消", "Cancel" },
            { "預設（淺色柔和）", "Default (soft light)" },
            { "iOS（淺色）", "iOS (light)" },
            { "暗色（午夜）", "Dark (midnight)" },
            { "Winamp（深色經典）", "Winamp (classic dark)" },
            { "Y2K（千禧銀）", "Y2K (millennium silver)" },
            { "待辦", "To do" },
            { "進行中", "Doing" },
            { "已完成", "Done" },
            { "歡迎使用 Mello", "Welcome to Mello" },
            { "雙擊便籤編輯；拖曳可移到其他類別。\r\n右鍵有更多選項。\r\nCtrl+Alt+N 快速新增，Ctrl+Alt+B 叫出看板。", "Double-click a note to edit it; drag it to move it to another list.\r\nRight-click for more options.\r\nCtrl+Alt+N adds a note, Ctrl+Alt+B shows the board." },
            { "試試到期提醒", "Try a due-date reminder" },
            { "讀取 data.json 失敗，已另存為：\n", "Could not read data.json. It was saved as:\n" },
            { "\n\n可從雲端備份還原（備份 → 從備份載入）。", "\n\nYou can restore from a backup (Backup → Load from backup)." },
            { "尚未設定備份資料夾", "No backup folder is set" },
            { "全部", "All" },
            { "未完成", "Open" },
            { "今天到期", "Due today" },
            { "已逾期", "Overdue" },
            { "7 天內到期", "Due in 7 days" },
            { "重要／緊急", "High / urgent" },
            { "手動排序", "Manual" },
            { "依到期日", "By due date" },
            { "依重要性", "By priority" },
            { "依建立時間", "By created" },
            { "釘在桌面", "On desktop" },
            { "一般視窗", "Normal" },
            { "最上層", "On top" },
            { "Mello 桌面看板", "Mello desktop board" },
            { "＋ 新便籤", "＋ New note" },
            { "新增便籤 (Ctrl+N / 全域 Ctrl+Alt+N)", "New note (Ctrl+N / global Ctrl+Alt+N)" },
            { "類別", "Lists" },
            { "所屬類別", "List" },
            { "管理類別（新增、改名、顏色、順序）", "Manage lists (add, rename, color, order)" },
            { "篩選", "Filter" },
            { "排序", "Sort" },
            { "搜尋", "Search" },
            { "搜尋標題／內容 (Ctrl+F)", "Search titles and content (Ctrl+F)" },
            { "視窗模式：釘在桌面＝待在所有視窗最底層，像桌面小工具", "Window mode: On desktop = stays below all windows, like a desktop widget" },
            { "設定", "Settings" },
            { "備份", "Backup" },
            { "立即備份到雲端資料夾", "Back up to cloud folder now" },
            { "從備份載入…", "Load from backup…" },
            { "開啟備份資料夾", "Open backup folder" },
            { "開啟本機資料資料夾", "Open local data folder" },
            { "顯示看板 (Ctrl+Alt+B)", "Show board (Ctrl+Alt+B)" },
            { "新增便籤 (Ctrl+Alt+N)", "New note (Ctrl+Alt+N)" },
            { "立即備份", "Back up now" },
            { "開機自動啟動", "Start with Windows" },
            { "結束", "Exit" },
            { "偵測到 Google 雲端硬碟：\n", "Google Drive found:\n" },
            { "\n\n要自動備份便籤到這裡嗎？（會建立 Mello 資料夾）\n之後可在「設定」更改。", "\n\nBack up your notes here automatically? (A Mello folder will be created.)\nYou can change this later in Settings." },
            { "雲端備份比本機新：\n  來自電腦：", "The cloud backup is newer than the data on this computer:\n  From computer: " },
            { "\n  儲存時間：", "\n  Saved at: " },
            { "\n  本機時間：", "\n  Local data: " },
            { "（無）", "(none)" },
            { "\n\n要載入雲端版本嗎？\n（本機目前的資料會先另存一份）", "\n\nLoad the cloud version?\n(Your current local data will be saved as a copy first.)" },
            { "Mello 仍在執行", "Mello is still running" },
            { "看板已收到系統匣。點系統匣圖示或按 Ctrl+Alt+B 叫回。", "The board is in the system tray. Click the tray icon or press Ctrl+Alt+B to bring it back." },
            { "無法設定開機啟動：", "Could not set Start with Windows: " },
            { "儲存失敗：", "Save failed: " },
            { "尚未設定備份資料夾。要現在開啟設定嗎？", "No backup folder is set. Open Settings now?" },
            { "偵測到其他電腦的變更", "Changes from another computer" },
            { "雲端上另一台電腦的版本已另存為：\n", "The version from another computer was saved as:\n" },
            { "\n可用「備份 → 從備份載入」查看。", "\nOpen it with Backup → Load from backup." },
            { "備份完成", "Backup complete" },
            { "備份失敗", "Backup failed" },
            { "備份失敗：\n", "Backup failed:\n" },
            { "未設定雲端備份", "Cloud backup off" },
            { "上次備份 ", "Last backup " },
            { "備份：尚未執行", "Backup: not run yet" },
            { "Mello 資料 (*.json)|*.json", "Mello data (*.json)|*.json" },
            { "選擇要載入的備份", "Choose a backup to load" },
            { "載入這個檔案？\n", "Load this file?\n" },
            { "\n\n便籤 ", "\n\n" },
            { " 個，儲存於 ", " notes, saved " },
            { "（", " (" },
            { "）\n本機目前資料會先另存一份。", ")\nYour current local data will be saved as a copy first." },
            { "載入失敗：", "Load failed: " },
            { "尚未設定備份資料夾。", "No backup folder is set." },
            { "＋ 新增類別", "＋ Add list" },
            { "共 {0} 個便籤 · 未完成 {1} · 今天到期 {2} · 已逾期 {3}", "{0} notes · {1} open · {2} due today · {3} overdue" },
            { "Mello：", "Mello: " },
            { " 個已逾期", " overdue" },
            { "刪除便籤「", "Delete note \"" },
            { "（無標題）", "(untitled)" },
            { "」？", "\"?" },
            { "新增類別", "Add list" },
            { "類別名稱：", "List name:" },
            { "已有同名類別。", "A list with this name already exists." },
            { "重新命名類別", "Rename list" },
            { "新名稱：", "New name:" },
            { "至少要保留一個類別。", "You need to keep at least one list." },
            { "刪除類別「", "Delete list \"" },
            { "\n其中 ", "\n" },
            { " 個便籤會移到「", " note(s) will move to \"" },
            { "」。", "\"." },
            { "稍後提醒 · 已到期", "Snoozed · Due now" },
            { "稍後提醒 · 即將到期", "Snoozed · Due soon" },
            { "已到期！", "Due now!" },
            { "即將到期（剩 ", "Due soon (" },
            { "）", " left)" },
            { "Mello 到期提醒", "Mello reminder" },
            { "還有 ", "" },
            { " 個便籤到期或即將到期，打開看板查看。", " more notes are due or due soon. Open the board to see them." },
            { "在「", "Add a note to \"" },
            { "」新增便籤", "\"" },
            { "（沒有便籤，按 ＋ 新增或拖曳到這裡）", "(No notes. Click ＋ or drag one here.)" },
            { "在此新增便籤", "New note here" },
            { "重新命名…", "Rename…" },
            { "變更顏色…", "Change color…" },
            { "往左移", "Move left" },
            { "往右移", "Move right" },
            { "刪除類別…", "Delete list…" },
            { "\n重要性：", "\nPriority: " },
            { "\n到期：", "\nDue: " },
            { "\n建立：", "\nCreated: " },
            { "\n\n雙擊編輯 · 拖曳移動 · 右鍵選單", "\n\nDouble-click to edit · Drag to move · Right-click for menu" },
            { "（空白便籤）", "(empty note)" },
            { "編輯…", "Edit…" },
            { "標記為未完成", "Mark as not done" },
            { "標記為完成", "Mark as done" },
            { "重要性", "Priority" },
            { "到期日", "Due date" },
            { "今天 18:00", "Today 18:00" },
            { "明天 09:00", "Tomorrow 09:00" },
            { "3 天後 09:00", "In 3 days 09:00" },
            { "下週一 09:00", "Next Monday 09:00" },
            { "清除到期日", "Clear due date" },
            { "顏色", "Color" },
            { "自訂…", "Custom…" },
            { "移到類別", "Move to list" },
            { "複製一份", "Duplicate" },
            { "刪除", "Delete" },
            { "新增便籤", "New note" },
            { "編輯便籤", "Edit note" },
            { "標題", "Title" },
            { "內容", "Notes" },
            { "今晚", "Tonight" },
            { "明天", "Tomorrow" },
            { "下週", "+1 week" },
            { "預覽", "Preview" },
            { "便籤標題", "Note title" },
            { "Ctrl+Enter 儲存", "Ctrl+Enter to save" },
            { "儲存", "Save" },
            { "請輸入標題或內容。", "Enter a title or some content." },
            { "請選擇或輸入類別。", "Choose or type a list." },
            { "確定刪除這個便籤？", "Delete this note?" },
            { "管理類別", "Manage lists" },
            { "新增…", "Add…" },
            { "上移", "Move up" },
            { "下移", "Move down" },
            { "刪除…", "Delete…" },
            { "關閉", "Close" },
            { "請先選擇一個類別。", "Select a list first." },
            { "主題", "Theme" },
            { "語言", "Language" },
            { "雲端備份（Google 雲端硬碟）", "Cloud backup (Google Drive)" },
            { "備份資料夾", "Folder" },
            { "瀏覽…", "Browse…" },
            { "選擇備份位置（建議選 Google 雲端硬碟裡的資料夾）", "Choose a backup location (a folder in Google Drive is recommended)" },
            { "自動偵測 Google 雲端硬碟", "Find Google Drive" },
            { "找不到 Google 雲端硬碟資料夾。\n請先安裝並登入「Google 雲端硬碟電腦版 (Google Drive for desktop)」，或手動選擇資料夾。", "Google Drive folder not found.\nInstall and sign in to Google Drive for desktop, or choose a folder yourself." },
            { "自動備份（變更後約 1.5 分鐘內、關閉時）", "Back up automatically (about 1.5 min after changes, and on exit)" },
            { "保留每日快照", "Keep snapshots" },
            { "天", "days" },
            { "到期前提醒", "Remind before due" },
            { "分鐘（0＝只在到期時提醒）", "min (0 = only when due)" },
            { "看板透明度", "Opacity" },
            { "欄寬", "Column width" },
            { "看板背景色", "Board color" },
            { "預設", "Default" },
            { "顯示已完成的便籤", "Show done notes" },
            { "在工作列顯示圖示（按關閉鈕會最小化到工作列）", "Show icon on the taskbar (Close minimizes to the taskbar)" },
            { "備份資料夾不存在：\n", "The backup folder does not exist:\n" },
            { "\n資料位置：", "\nData folder: " },
            { "開啟", "Open" },
            { "10 分後", "In 10 min" },
            { "1 小時後", "In 1 hour" },
            { "完成", "Done" },
            { "到期：", "Due: " },
            { "　類別：", "   List: " },
            { "「", "\"" },
            { "」最多只能放 ", "\" can hold at most " },
            { " 張卡片。\n多工有害身體健康，先把手上的事情完成吧！", " cards.\nMultitasking is bad for your health. Finish something first!" },
            { "數量上限", "WIP limit" },
            { "：最多幾張卡片？（0＝不限）", ": maximum number of open cards? (0 = no limit)" },
            { " · 已滿", " · full" },
            { "設定數量上限…", "Set WIP limit…" },
            { "檢查清單", "Checklist" },
            { "編輯項目", "Edit item" },
            { "項目內容：", "Item:" },
            { "移除", "Remove" },
            { "加入", "Add" },
            { "限制數量的類別", "Limit list" },
            { "最多", "Max" },
            { "張（0＝不限）", "(0 = none)" },
            { "完成類別", "Done list" },
            { "（拖進來會勾選全部檢查項目）", "(checks all checklist items)" },
            { "封存「", "Archive all " },
            { "」裡的 ", " cards in \"" },
            { " 張卡片？\n之後可以從工具列的「封存」還原。", "\"?\nYou can restore them later from Archive on the toolbar." },
            { "每週封存", "Weekly archive" },
            { "已封存「", "Archived \"" },
            { "」的 ", "\": " },
            { " 張卡片。", " card(s)." },
            { "封存", "Archive" },
            { "查看與還原封存的卡片", "View and restore archived cards" },
            { "封存這一欄的所有卡片…", "Archive all cards in this list…" },
            { "取消指派", "Unassign" },
            { "開始 ", "Started " },
            { "\n負責人：", "\nAssignee: " },
            { "\n開始：", "\nStarted: " },
            { "每週五 15:00 後自動封存完成類別的卡片", "Archive cards in the done list every Friday after 15:00" },
            { "進行中類別", "In-progress list" },
            { "指派給", "Assign to" },
            { "（卡片進來時自動指派給你，並標上當天日期）", "(assigns cards to you and adds today's date)" },
            { "封存的卡片", "Archived cards" },
            { "封存時間", "Archived" },
            { "還原", "Restore" },
            { "永久刪除", "Delete forever" },
            { "永久刪除選取的 ", "Permanently delete " },
            { " 張卡片？此動作無法復原。", " selected card(s)? This cannot be undone." }
        };

        public const string DefaultNoteColor = "#FFF59D";
        public const string DueFmt = "yyyy-MM-dd HH:mm";
        public static readonly string[] Palette = {
            "#FFF59D", "#FFCC80", "#F8BBD0", "#E1BEE7", "#BBDEFB",
            "#B2EBF2", "#C8E6C9", "#DCEDC8", "#EEEEEE", "#FFFFFF" };
        public static readonly string[] PriorityNames = { "低", "一般", "重要", "緊急" };
        public static float Scale = 1f;
        public static Font UiFont, TitleFont, TitleDoneFont, BodyFont, SmallFont, SmallBold, HeaderFont;
        public static Icon AppIcon, TrayIcon;

        public static void Init()
        {
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) Scale = g.DpiX / 96f; } catch { Scale = 1f; }
            string fam = "Microsoft JhengHei UI";
            using (var test = new Font(fam, 9f)) if (test.Name != fam) fam = "Microsoft JhengHei";
            UiFont = new Font(fam, 9f);
            TitleFont = new Font(fam, 10f, FontStyle.Bold);
            TitleDoneFont = new Font(fam, 10f, FontStyle.Bold | FontStyle.Strikeout);
            BodyFont = new Font(fam, 9f);
            SmallFont = new Font(fam, 8f);
            SmallBold = new Font(fam, 8f, FontStyle.Bold);
            HeaderFont = new Font(fam, 10f, FontStyle.Bold);
            AppIcon = LoadEmbeddedIcon() ?? MakeIcon();
            try { TrayIcon = new Icon(AppIcon, SystemInformation.SmallIconSize); } catch { TrayIcon = AppIcon; }
        }

        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static string NowStr() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture); }

        public static DateTime? ParseDue(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            DateTime d;
            if (DateTime.TryParseExact(s, DueFmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return null;
        }
        public static string FmtDue(DateTime d) { return d.ToString(DueFmt, CultureInfo.InvariantCulture); }

        public static Color ParseColor(string hex, Color fallback)
        {
            try { if (!string.IsNullOrEmpty(hex)) return ColorTranslator.FromHtml(hex); } catch { }
            return fallback;
        }
        public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
        public static Color TextOn(Color bg)
        {
            double l = (0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B) / 255.0;
            return l > 0.58 ? Color.FromArgb(33, 33, 33) : Color.White;
        }
        public static Color Blend(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        public static Color PriorityColor(int p)
        {
            switch (p)
            {
                case 0: return Color.FromArgb(158, 158, 158);
                case 2: return Color.FromArgb(251, 140, 0);
                case 3: return Color.FromArgb(229, 57, 53);
                default: return Color.FromArgb(66, 133, 244);
            }
        }

        public static GraphicsPath RoundRect(Rectangle r, int rad)
        {
            var p = new GraphicsPath();
            int d = rad * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static string DueText(Note n, out Color color, out bool bold)
        {
            color = Color.Empty; bold = false;
            var d = ParseDue(n.Due);
            if (d == null) return null;
            DateTime due = d.Value, now = DateTime.Now;
            string fmt = due.Year == now.Year ? "M/d (ddd) HH:mm" : "yyyy/M/d HH:mm";
            string s = due.ToString(fmt, Cul);
            if (n.Done) return U.T("到期 ") + s;
            TimeSpan left = due - now;
            if (left.TotalSeconds < 0)
            {
                color = Color.FromArgb(198, 40, 40); bold = true;
                return U.T("已逾期 ") + Span(-left) + " · " + s;
            }
            if (left.TotalHours < 24) { color = Color.FromArgb(230, 81, 0); bold = true; return U.T("剩 ") + Span(left) + " · " + s; }
            if (left.TotalDays < 3) color = Color.FromArgb(191, 120, 0);
            return U.T("到期 ") + s;
        }
        public static string Span(TimeSpan t)
        {
            if (t.TotalMinutes < 60) return Math.Max(1, (int)t.TotalMinutes) + U.T(" 分");
            if (t.TotalHours < 48) return (int)t.TotalHours + U.T(" 小時");
            return (int)t.TotalDays + U.T(" 天");
        }

        static Icon LoadEmbeddedIcon()
        {
            try
            {
                using (var st = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Mello.ico"))
                    return st == null ? null : new Icon(st);
            }
            catch { return null; }
        }

        static Icon MakeIcon()
        {
            try
            {
                using (var bmp = new Bitmap(32, 32))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (var path = RoundRect(new Rectangle(2, 2, 28, 28), 6))
                    using (var b = new SolidBrush(Color.FromArgb(229, 72, 77))) g.FillPath(b, path);
                    using (var path = RoundRect(new Rectangle(5, 5, 22, 22), 4))
                    using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
                    using (var p = new Pen(Color.Black, 2.4f))
                    {
                        p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                        g.DrawLines(p, new[] { new Point(7, 18), new Point(10, 18), new Point(12, 10), new Point(16, 19), new Point(20, 10), new Point(22, 21), new Point(23, 18), new Point(25, 18) });
                    }
                    IntPtr h = bmp.GetHicon();
                    var ic = (Icon)Icon.FromHandle(h).Clone();
                    NativeMethods.DestroyIcon(h);
                    return ic;
                }
            }
            catch { return SystemIcons.Application; }
        }

        public static DialogResult Msg(string text, MessageBoxButtons b, MessageBoxIcon i)
        {
            using (var owner = new Form())
            {
                owner.TopMost = true; owner.ShowInTaskbar = false; owner.StartPosition = FormStartPosition.Manual;
                owner.Location = new Point(-3000, -3000); owner.Size = new Size(1, 1); owner.FormBorderStyle = FormBorderStyle.None;
                owner.Show();
                return MessageBox.Show(owner, text, "Mello", b, i);
            }
        }
        public static void Info(string t) { Msg(t, MessageBoxButtons.OK, MessageBoxIcon.Information); }
        public static void Warn(string t) { Msg(t, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        public static bool Ask(string t) { return Msg(t, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }

        public static string InputBox(string title, string prompt, string def)
        {
            using (var f = new Form())
            {
                DialogBase.Setup(f, title);
                f.ClientSize = new Size(S(340), S(112));
                var l = new Label { Text = prompt, Left = S(12), Top = S(12), AutoSize = true };
                var t = new TextBox { Left = S(12), Top = S(36), Width = S(316), Text = def ?? "" };
                var ok = new Button { Text = U.T("確定"), DialogResult = DialogResult.OK, Left = S(168), Top = S(74), Width = S(76), Height = S(28) };
                var cancel = new Button { Text = U.T("取消"), DialogResult = DialogResult.Cancel, Left = S(252), Top = S(74), Width = S(76), Height = S(28) };
                f.Controls.AddRange(new Control[] { l, t, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
                return f.ShowDialog() == DialogResult.OK ? t.Text.Trim() : null;
            }
        }

        public static string PickColor(string current)
        {
            using (var cd = new ColorDialog())
            {
                cd.FullOpen = true; cd.Color = ParseColor(current, Color.White);
                cd.CustomColors = Palette.Select(h => { var c = ParseColor(h, Color.White); return c.R | (c.G << 8) | (c.B << 16); }).ToArray();
                using (var owner = new Form { TopMost = true, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterScreen, Size = new Size(1, 1), FormBorderStyle = FormBorderStyle.None, Opacity = 0 })
                {
                    owner.Show();
                    return cd.ShowDialog(owner) == DialogResult.OK ? Hex(cd.Color) : null;
                }
            }
        }

        public static string DetectGoogleDrive()
        {
            string[] names = { "My Drive", "我的雲端硬碟", "我的云端硬盘", "Meine Ablage", "Mon Drive", "Mi unidad" };
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType == DriveType.CDRom || !d.IsReady) continue;
                    foreach (var n in names)
                    {
                        string p = Path.Combine(d.RootDirectory.FullName, n);
                        if (Directory.Exists(p)) return p;
                    }
                }
                catch { }
            }
            string up = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string[] legacy = { @"Google Drive\My Drive", "Google Drive", "Google 雲端硬碟", "我的雲端硬碟" };
            foreach (var n in legacy)
            {
                string p = Path.Combine(up, n);
                if (Directory.Exists(p)) return p;
            }
            return null;
        }
    }

    // ================================================================ 主題
    public class Theme
    {
        public string Key, Name;
        public bool Dark, Glossy;
        public Color Board, Board2;               // Board2 不是 Empty 時畫漸層
        public Color Column, ColumnHot, Hint;
        public Color Bar, Bar2, BarText, BarBorder;
        public Color Menu, MenuText, MenuHover, MenuBorder;
        public Color Input, InputText;
        public Color CardDarkBase;                // 深色主題：便籤顏色混入的底色
        public Color AddCatBack, AddCatText;
        public int CardRadius, HeaderRadius, ColumnRadius;
        public string[] Palette;
        public string HeaderStyle = "fill";      // fill / dot / gloss / lcd / ios
        public Color Accent = Color.FromArgb(30, 80, 160);   // 光澤邊框、hover、強調
        public Color HeaderPlus = Color.Empty;    // 欄標題 ＋ 的顏色（Empty＝自動）
        public Color StatusBack = Color.Empty, StatusText = Color.Empty;
        public int ShadowAlpha = 40;
        public bool CardBorder = true, Bevel;

        public static readonly Theme[] All;
        static Theme current;
        public static Theme Current { get { return current ?? All[0]; } set { current = value; } }

        static Color C(string h) { return ColorTranslator.FromHtml(h); }

        static Theme()
        {
            All = new[] {
                new Theme {
                    Key = "default", Name = "預設（淺色柔和）",
                    Board = C("#DDE3EA"), Board2 = C("#E9E4EE"),
                    Column = C("#F5F6F8"), ColumnHot = C("#E3ECF8"), Hint = C("#9AA3AE"),
                    Bar = C("#FBFBFD"), Bar2 = C("#F1F3F6"), BarText = C("#3A4552"), BarBorder = C("#D5DAE1"),
                    Menu = C("#FFFFFF"), MenuText = C("#2E3640"), MenuHover = C("#E6EEF8"), MenuBorder = C("#C9D0D8"),
                    Input = Color.White, InputText = C("#2E3640"),
                    AddCatBack = C("#EEF1F5"), AddCatText = C("#5B6672"),
                    CardRadius = 7, HeaderRadius = 6,
                    Palette = new[] { "#FFF59D", "#FFCC80", "#F8BBD0", "#E1BEE7", "#BBDEFB", "#B2EBF2", "#C8E6C9", "#DCEDC8", "#EEEEEE", "#FFFFFF" } },
                new Theme {
                    Key = "ios", Name = "iOS（淺色）", HeaderStyle = "ios",
                    Board = C("#F2F2F7"), Board2 = Color.Empty,
                    Column = C("#FFFFFF"), ColumnHot = C("#E8F1FF"), Hint = C("#8E8E93"),
                    Bar = C("#F9F9FB"), Bar2 = C("#F4F4F7"), BarText = C("#007AFF"), BarBorder = C("#D1D1D6"),
                    Menu = C("#FFFFFF"), MenuText = C("#1C1C1E"), MenuHover = C("#E5E5EA"), MenuBorder = C("#D1D1D6"),
                    Input = C("#E9E9EE"), InputText = C("#1C1C1E"),
                    AddCatBack = C("#FFFFFF"), AddCatText = C("#007AFF"),
                    StatusBack = C("#F9F9FB"), StatusText = C("#8E8E93"),
                    Accent = C("#007AFF"), HeaderPlus = C("#007AFF"),
                    CardRadius = 12, HeaderRadius = 0, ColumnRadius = 12, ShadowAlpha = 22, CardBorder = false,
                    Palette = new[] { "#FFE58F", "#FFCC80", "#FFB3B0", "#B8F0C2", "#B5EFE6", "#B3E5F2", "#B3D7FF", "#C9C9FF", "#E5E5EA", "#FFFFFF" } },
                new Theme {
                    Key = "dark", Name = "暗色（午夜）", Dark = true, HeaderStyle = "dot",
                    Board = C("#0E131D"), Board2 = C("#141B2B"),
                    Column = C("#1A2130"), ColumnHot = C("#22324D"), Hint = C("#6B778C"),
                    Bar = C("#171D29"), Bar2 = C("#131925"), BarText = C("#D3DBE8"), BarBorder = C("#262F40"),
                    Menu = C("#1C2331"), MenuText = C("#D8DFEA"), MenuHover = C("#2A3750"), MenuBorder = C("#323D52"),
                    Input = C("#232B3B"), InputText = C("#E2E8F0"),
                    CardDarkBase = C("#1F2635"),
                    AddCatBack = C("#1A2130"), AddCatText = C("#9FB0C8"),
                    Accent = C("#74C0FC"), ShadowAlpha = 110,
                    CardRadius = 7, HeaderRadius = 6,
                    Palette = new[] { "#FFE066", "#FFA94D", "#F783AC", "#B197FC", "#74C0FC", "#66D9E8", "#69DB7C", "#A9E34B", "#ADB5BD", "#F1F3F5" } },
                new Theme {
                    Key = "winamp", Name = "Winamp（深色經典）", Dark = true, HeaderStyle = "lcd", Bevel = true,
                    Board = C("#14141B"), Board2 = C("#1D1D27"),
                    Column = C("#292935"), ColumnHot = C("#34344A"), Hint = C("#6E6E86"),
                    Bar = C("#5B5B70"), Bar2 = C("#2E2E3A"), BarText = C("#E4E4EC"), BarBorder = C("#0C0C10"),
                    Menu = C("#2A2A35"), MenuText = C("#DADAE2"), MenuHover = C("#3E3E56"), MenuBorder = C("#5A5A6C"),
                    Input = C("#000000"), InputText = C("#00E400"),
                    CardDarkBase = C("#23232D"),
                    AddCatBack = C("#292935"), AddCatText = C("#00E400"),
                    StatusBack = C("#000000"), StatusText = C("#00E400"),
                    Accent = C("#00E400"), HeaderPlus = C("#00E400"), ShadowAlpha = 120,
                    CardRadius = 2, HeaderRadius = 0,
                    Palette = new[] { "#F0C000", "#FF9A1F", "#00E400", "#7CFFB2", "#4FC3F7", "#9DB4FF", "#FF6B5B", "#E8E8EE", "#A8A8B8", "#FFFFFF" } },
                new Theme {
                    Key = "y2k", Name = "Y2K（千禧銀）", Glossy = true, HeaderStyle = "gloss",
                    Board = C("#EEF1F5"), Board2 = C("#A9B0BC"),
                    Column = C("#F6F7F9"), ColumnHot = C("#E1E7EF"), Hint = C("#8A93A0"),
                    Bar = C("#FFFFFF"), Bar2 = C("#BAC1CB"), BarText = C("#2A323D"), BarBorder = C("#8E97A4"),
                    Menu = C("#F9FAFB"), MenuText = C("#2A323D"), MenuHover = C("#DCE2EA"), MenuBorder = C("#A3ACB8"),
                    Input = Color.White, InputText = C("#2A323D"),
                    AddCatBack = C("#FFFFFF"), AddCatText = C("#4A5566"),
                    Accent = C("#5D6878"), ShadowAlpha = 60,
                    CardRadius = 12, HeaderRadius = 14,
                    Palette = new[] { "#E4E8EE", "#C9D1DC", "#F7F8FA", "#BEE7FF", "#9FD8EE", "#C8F2E4", "#D9F3A6", "#FFF1A8", "#FFD9A8", "#AEB6C2" } },
            };
        }

        public static Theme Find(string key) { return All.FirstOrDefault(t => t.Key == key); }
        public static Theme Get(string key) { return Find(key) ?? All[0]; }

        /// 便籤在此主題下實際顯示的底色
        public Color CardBack(Color noteColor, bool done)
        {
            var bg = Dark ? U.Blend(noteColor, CardDarkBase, 0.72) : noteColor;
            if (done) bg = U.Blend(bg, Dark ? C("#262C38") : C("#E4E4E4"), 0.65);
            return bg;
        }

        /// 在亮或暗底色上都看得清楚的強調色（逾期紅、將到期橘）
        public static Color Readable(Color c, Color bg)
        {
            return U.TextOn(bg) == Color.White ? U.Blend(c, Color.White, 0.45) : c;
        }

        public static void FillGloss(Graphics g, GraphicsPath path, Rectangle r, Color c)
        {
            using (var lg = new LinearGradientBrush(new Rectangle(r.X, r.Y - 1, r.Width, r.Height + 2), U.Blend(c, Color.White, 0.6), c, LinearGradientMode.Vertical))
                g.FillPath(lg, path);
            var top = new Rectangle(r.X + 2, r.Y + 1, r.Width - 4, Math.Max(2, r.Height / 2 - 1));
            var state = g.Save();
            g.SetClip(path);
            using (var hp = U.RoundRect(top, Math.Max(2, Math.Min(top.Height / 2, U.S(8)))))
            using (var hb = new LinearGradientBrush(new Rectangle(top.X, top.Y - 1, top.Width, top.Height + 2), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(10, 255, 255, 255), LinearGradientMode.Vertical))
                g.FillPath(hb, hp);
            g.Restore(state);
        }

        public void ApplyTo(ToolStripComboBox cb)
        {
            cb.ComboBox.FlatStyle = Dark ? FlatStyle.Flat : FlatStyle.Standard;
            cb.ComboBox.BackColor = Input; cb.ComboBox.ForeColor = InputText;
        }
        public void ApplyTo(ToolStripTextBox tb)
        {
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = Input; tb.ForeColor = InputText;
        }
    }

    public class ThemeColors : ProfessionalColorTable
    {
        Theme t;
        public ThemeColors(Theme t) { this.t = t; UseSystemColors = false; }
        public override Color ToolStripDropDownBackground { get { return t.Menu; } }
        public override Color ImageMarginGradientBegin { get { return t.Menu; } }
        public override Color ImageMarginGradientMiddle { get { return t.Menu; } }
        public override Color ImageMarginGradientEnd { get { return t.Menu; } }
        public override Color MenuBorder { get { return t.MenuBorder; } }
        public override Color MenuItemBorder { get { return t.MenuBorder; } }
        public override Color MenuItemSelected { get { return t.MenuHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return t.MenuHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return t.MenuHover; } }
        public override Color MenuItemPressedGradientBegin { get { return t.MenuHover; } }
        public override Color MenuItemPressedGradientEnd { get { return t.MenuHover; } }
        public override Color ButtonSelectedHighlight { get { return t.MenuHover; } }
        public override Color ButtonSelectedGradientBegin { get { return t.MenuHover; } }
        public override Color ButtonSelectedGradientMiddle { get { return t.MenuHover; } }
        public override Color ButtonSelectedGradientEnd { get { return t.MenuHover; } }
        public override Color ButtonSelectedBorder { get { return t.MenuBorder; } }
        public override Color ButtonPressedGradientBegin { get { return U.Blend(t.MenuHover, t.MenuBorder, 0.4); } }
        public override Color ButtonPressedGradientMiddle { get { return U.Blend(t.MenuHover, t.MenuBorder, 0.4); } }
        public override Color ButtonPressedGradientEnd { get { return U.Blend(t.MenuHover, t.MenuBorder, 0.4); } }
        public override Color ButtonPressedBorder { get { return t.MenuBorder; } }
        public override Color CheckBackground { get { return t.MenuHover; } }
        public override Color CheckSelectedBackground { get { return t.MenuHover; } }
        public override Color CheckPressedBackground { get { return t.MenuHover; } }
        public override Color SeparatorDark { get { return t.MenuBorder; } }
        public override Color SeparatorLight { get { return t.Menu; } }
        public override Color StatusStripGradientBegin { get { return t.Bar; } }
        public override Color StatusStripGradientEnd { get { return t.Bar2; } }
        public override Color ToolStripBorder { get { return t.BarBorder; } }
    }

    public class ThemeRenderer : ToolStripProfessionalRenderer
    {
        Theme t;
        public ThemeRenderer(Theme t) : base(new ThemeColors(t)) { this.t = t; RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) { base.OnRenderToolStripBackground(e); return; }
            var r = new Rectangle(Point.Empty, e.ToolStrip.Size);
            bool statusBar = e.ToolStrip is StatusStrip;
            Color a = statusBar ? t.Bar2 : t.Bar, b = statusBar ? t.Bar : t.Bar2;
            if (statusBar && !t.StatusBack.IsEmpty) { a = t.StatusBack; b = t.StatusBack; }
            using (var lg = new LinearGradientBrush(new Rectangle(0, -1, Math.Max(1, r.Width), r.Height + 2), a, b, LinearGradientMode.Vertical))
                e.Graphics.FillRectangle(lg, r);
            if (t.Glossy && !statusBar)
                using (var hb = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                    e.Graphics.FillRectangle(hb, 0, 0, r.Width, r.Height / 2);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown) { base.OnRenderToolStripBorder(e); return; }
            using (var p = new Pen(t.BarBorder))
            {
                if (e.ToolStrip is StatusStrip) e.Graphics.DrawLine(p, 0, 0, e.ToolStrip.Width, 0);
                else e.Graphics.DrawLine(p, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool menu = e.ToolStrip is ToolStripDropDown;
            var c = menu ? t.MenuText : t.BarText;
            if (e.ToolStrip is StatusStrip && !t.StatusText.IsEmpty) c = t.StatusText;
            if (e.Item.ForeColor == Color.Firebrick) c = Theme.Readable(Color.Firebrick, menu ? t.Menu : (e.ToolStrip is StatusStrip && !t.StatusBack.IsEmpty ? t.StatusBack : t.Bar));
            if (!e.Item.Enabled) c = U.Blend(c, menu ? t.Menu : t.Bar, 0.55);
            e.TextColor = c;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = (e.Item != null && e.Item.Owner is ToolStripDropDown) ? t.MenuText : t.BarText;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var r = e.ImageRectangle;
            using (var b = new SolidBrush(t.MenuHover)) e.Graphics.FillRectangle(b, r);
            using (var p = new Pen(t.MenuText, 2f))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawLines(p, new[] { new Point(r.X + r.Width / 4, r.Y + r.Height / 2), new Point(r.X + r.Width / 2 - 1, r.Bottom - r.Height / 4), new Point(r.Right - r.Width / 5, r.Y + r.Height / 4) });
            }
        }
    }

    /// 看板底板：支援漸層背景
    public class BoardPanel : FlowLayoutPanel
    {
        public Color Back1, Back2;
        public BoardPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            Scroll += (s, e) => Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var r = ClientRectangle;
            if (r.Width <= 0 || r.Height <= 0) return;
            if (Back2.IsEmpty || Back2 == Back1)
                using (var b = new SolidBrush(Back1)) e.Graphics.FillRectangle(b, r);
            else
                using (var lg = new LinearGradientBrush(new Rectangle(0, -1, r.Width, r.Height + 2), Back1, Back2, LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(lg, r);
        }
    }

    // ================================================================ 儲存 / 備份
    public class Store
    {
        public AppData Data;
        public string Dir, DataPath;
        public string LastRemoteSavedAt;

        public Store()
        {
            Dir = AppDomain.CurrentDomain.BaseDirectory;
            DataPath = Path.Combine(Dir, "data.json");
        }

        static JavaScriptSerializer Ser() { var s = new JavaScriptSerializer(); s.MaxJsonLength = int.MaxValue; return s; }

        public static AppData LoadFile(string path)
        {
            var d = Ser().Deserialize<AppData>(File.ReadAllText(path, Encoding.UTF8));
            Normalize(d);
            return d;
        }

        public static void Normalize(AppData d)
        {
            if (d.Categories == null) d.Categories = new List<Category>();
            if (d.Notes == null) d.Notes = new List<Note>();
            if (d.Settings == null) d.Settings = new Settings();
            if (d.Version < 2 && d.Settings.BoardColor == "#33414E") d.Settings.BoardColor = null;   // 舊版預設色 → 改用主題
            if (d.Version < 4 && string.IsNullOrEmpty(d.Settings.InProgressList))
            {
                var ip = d.Categories.FirstOrDefault(c => new[] { "ongoing", "doing", "in progress", "進行中" }.Contains((c.Name ?? "").Trim().ToLowerInvariant()));
                if (ip != null) d.Settings.InProgressList = ip.Name;
            }
            if (d.Version < 3 && string.IsNullOrEmpty(d.Settings.DoneList))
            {
                var done = d.Categories.FirstOrDefault(c => new[] { "done", "已完成", "完成" }.Contains((c.Name ?? "").Trim().ToLowerInvariant()));
                if (done != null) d.Settings.DoneList = done.Name;
            }
            if (string.IsNullOrEmpty(d.Settings.Theme) || Theme.Find(d.Settings.Theme) == null) d.Settings.Theme = "default";
            d.Categories.RemoveAll(c => c == null || string.IsNullOrWhiteSpace(c.Name));
            d.Notes.RemoveAll(n => n == null);
            if (string.IsNullOrEmpty(d.Settings.LastArchiveAt)) d.Settings.LastArchiveAt = U.NowStr();   // 從現在開始計算，不封存升級前的卡片
            if (d.Categories.Count == 0) d.Categories.Add(new Category { Name = U.T("待辦"), Color = "#90CAF9" });
            foreach (var n in d.Notes)
            {
                if (string.IsNullOrEmpty(n.Id)) n.Id = Guid.NewGuid().ToString("N");
                if (string.IsNullOrEmpty(n.Category)) n.Category = d.Categories[0].Name;
                if (!d.Categories.Any(c => c.Name == n.Category))
                    d.Categories.Add(new Category { Name = n.Category, Color = "#B0BEC5" });
                if (n.Priority < 0 || n.Priority > 3) n.Priority = 1;
            }
            foreach (var c in d.Categories) if (string.IsNullOrEmpty(c.Color)) c.Color = "#B0BEC5";
        }

        static AppData Default()
        {
            var d = new AppData { Version = 4, Settings = new Settings() };
            d.Categories = new List<Category> {
                new Category { Name = U.T("待辦"), Color = "#90CAF9" },
                new Category { Name = U.T("進行中"), Color = "#FFB74D" },
                new Category { Name = U.T("已完成"), Color = "#81C784" } };
            d.Settings.DoneList = d.Categories[2].Name;
            d.Settings.InProgressList = d.Categories[1].Name;
            d.Categories[1].Limit = 3;
            d.Notes = new List<Note> {
                new Note { Title = U.T("歡迎使用 Mello"), Category = U.T("待辦"), Color = "#FFF59D",
                    Body = U.T("雙擊便籤編輯；拖曳可移到其他類別。\r\n右鍵有更多選項。\r\nCtrl+Alt+N 快速新增，Ctrl+Alt+B 叫出看板。") },
                new Note { Title = U.T("試試到期提醒"), Category = U.T("待辦"), Color = "#BBDEFB", Priority = 2,
                    Due = U.FmtDue(DateTime.Today.AddDays(1).AddHours(9)) } };
            return d;
        }

        public void Load()
        {
            // 從舊名稱 DeskBoard 的資料夾接手資料（只在本資料夾還沒有 data.json 時）
            if (!File.Exists(DataPath))
            {
                try
                {
                    string old = Path.Combine(Path.GetDirectoryName(Dir.TrimEnd('\\', '/')) ?? Dir, "DeskBoard", "data.json");
                    if (File.Exists(old)) File.Copy(old, DataPath, false);
                }
                catch { }
            }
            if (File.Exists(DataPath))
            {
                try { Data = LoadFile(DataPath); return; }
                catch (Exception ex)
                {
                    string bad = Path.Combine(Dir, "data.corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                    try { File.Copy(DataPath, bad, true); } catch { }
                    U.Info(U.T("讀取 data.json 失敗，已另存為：\n") + bad + "\n\n" + ex.Message + U.T("\n\n可從雲端備份還原（備份 → 從備份載入）。"));
                }
            }
            Data = Default();
        }

        public void Save()
        {
            Data.Version = 4;
            Data.SavedAt = U.NowStr();
            Data.SavedBy = Environment.MachineName;
            string json = Ser().Serialize(Data);
            string tmp = DataPath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(DataPath))
            {
                try { File.Replace(tmp, DataPath, null); }
                catch { File.Copy(tmp, DataPath, true); File.Delete(tmp); }
            }
            else File.Move(tmp, DataPath);
        }

        public string BackupRoot
        {
            get
            {
                var bd = Data.Settings.BackupDir;
                return string.IsNullOrWhiteSpace(bd) ? null : Path.Combine(bd, "Mello");
            }
        }

        /// 雲端備份資料夾從舊名稱 DeskBoard 改成 Mello
        public void MigrateBackupFolder()
        {
            var bd = Data.Settings.BackupDir;
            if (string.IsNullOrWhiteSpace(bd)) return;
            string oldRoot = Path.Combine(bd, "DeskBoard"), newRoot = Path.Combine(bd, "Mello");
            if (!Directory.Exists(oldRoot) || Directory.Exists(newRoot)) return;
            try { Directory.Move(oldRoot, newRoot); }
            catch
            {
                try { CopyDir(oldRoot, newRoot); } catch { }
            }
        }

        static void CopyDir(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
        }

        public AppData PeekRemote()
        {
            var root = BackupRoot;
            if (root == null) return null;
            var p = Path.Combine(root, "data.json");
            if (!File.Exists(p)) return null;
            try { return LoadFile(p); } catch { return null; }
        }

        /// 回傳衝突檔路徑（若有）
        public string Backup()
        {
            var root = BackupRoot;
            if (root == null) throw new InvalidOperationException(U.T("尚未設定備份資料夾"));
            if (!File.Exists(DataPath)) Save();
            Directory.CreateDirectory(root);
            string hist = Path.Combine(root, "history");
            Directory.CreateDirectory(hist);
            string remote = Path.Combine(root, "data.json");
            string conflict = null;

            var r = PeekRemote();
            if (r != null && r.SavedAt != LastRemoteSavedAt && r.SavedBy != Environment.MachineName
                && r.SavedAt != Data.SavedAt)
            {
                conflict = Path.Combine(hist, "conflict-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Safe(r.SavedBy) + ".json");
                File.Copy(remote, conflict, true);
            }
            File.Copy(DataPath, remote, true);
            File.Copy(DataPath, Path.Combine(hist, "data-" + DateTime.Now.ToString("yyyyMMdd") + ".json"), true);
            LastRemoteSavedAt = Data.SavedAt;

            int keep = Math.Max(1, Data.Settings.KeepDays);
            foreach (var f in Directory.GetFiles(hist, "data-*.json").OrderByDescending(f => f).Skip(keep))
                try { File.Delete(f); } catch { }
            return conflict;
        }

        static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "unknown";
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        public void ReplaceWith(AppData incoming)
        {
            try { if (File.Exists(DataPath)) File.Copy(DataPath, Path.Combine(Dir, "data.before-load-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), true); }
            catch { }
            incoming.Settings = Data.Settings;   // 設定（視窗位置、備份路徑）保留本機
            Data = incoming;
            LastRemoteSavedAt = incoming.SavedAt;
            Save();
        }
    }

    // ================================================================ Win32
    static class NativeMethods
    {
        public const int WM_WINDOWPOSCHANGING = 0x0046, WM_HOTKEY = 0x0312;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1), HWND_TOP = IntPtr.Zero;
        public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
        public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000;

        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPOS { public IntPtr hwnd, hwndInsertAfter; public int x, y, cx, cy; public uint flags; }

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string name);
        [DllImport("user32.dll", EntryPoint = "SetWindowLong")] static extern int SetWindowLong32(IntPtr h, int idx, int val);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] static extern IntPtr SetWindowLongPtr64(IntPtr h, int idx, IntPtr val);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
        [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string idList);

        public static void DarkTitleBar(IntPtr h, bool dark)
        {
            try
            {
                int v = dark ? 1 : 0;
                if (DwmSetWindowAttribute(h, 20, ref v, 4) != 0) DwmSetWindowAttribute(h, 19, ref v, 4);
            }
            catch { }
        }
        public static void DarkScrollbars(Control c, bool dark)
        {
            if (c == null) return;
            EventHandler apply = (s, e) => { try { SetWindowTheme(c.Handle, dark ? "DarkMode_Explorer" : "Explorer", null); } catch { } };
            if (c.IsHandleCreated) apply(null, null); else c.HandleCreated += apply;
        }
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        /// 目前前景視窗是否屬於本程式（看板、對話框、選單、提醒）
        public static bool OurAppActive()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;
                uint pid; GetWindowThreadProcessId(fg, out pid);
                return pid == (uint)Process.GetCurrentProcess().Id;
            }
            catch { return false; }
        }

        public static void SetOwner(IntPtr h, IntPtr owner)
        {
            try
            {
                if (IntPtr.Size == 8) SetWindowLongPtr64(h, -8, owner);
                else SetWindowLong32(h, -8, owner.ToInt32());
            }
            catch { }
        }
        static int showMsg;
        public static int WM_SHOWME
        {
            get { if (showMsg == 0) { try { showMsg = RegisterWindowMessage("MELLO_SHOW_ME_7F3A"); } catch { showMsg = 0x8000 + 77; } } return showMsg; }
        }
    }

    // ================================================================ 進入點
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mtx = new System.Threading.Mutex(true, "Mello_SingleInstance_7F3A", out created))
            {
                if (!created)
                {
                    try { NativeMethods.PostMessage(new IntPtr(0xffff), NativeMethods.WM_SHOWME, IntPtr.Zero, IntPtr.Zero); } catch { }
                    return;
                }
                try { NativeMethods.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                U.Init();
                Application.Run(new BoardForm());
                GC.KeepAlive(mtx);
            }
        }
    }

    // ================================================================ 主看板
    public class BoardForm : Form
    {
        public Store Store;
        BoardPanel host;
        ToolStrip bar;
        ToolStripComboBox filterBox, sortBox, pinBox;
        ToolStripTextBox searchBox;
        StatusStrip status;
        ToolStripStatusLabel statusLabel, backupLabel;
        NotifyIcon tray;
        Timer saveTimer, remindTimer, backupTimer, searchTimer;
        bool exiting, backupPending, peek, hintShown, loaded;
        Timer sinkTimer;
        ToolStripMenuItem autoStartItem;

        static readonly string[] FilterKeys = { "all", "open", "today", "overdue", "week", "high" };
        static readonly string[] FilterNames = { "全部", "未完成", "今天到期", "已逾期", "7 天內到期", "重要／緊急" };
        static readonly string[] SortKeys = { "manual", "due", "priority", "created" };
        static readonly string[] SortNames = { "手動排序", "依到期日", "依重要性", "依建立時間" };
        static readonly string[] PinKeys = { "desktop", "normal", "top" };
        static readonly string[] PinNames = { "釘在桌面", "一般視窗", "最上層" };

        Settings Cfg { get { return Store.Data.Settings; } }

        public BoardForm()
        {
            Store = new Store();
            Store.Load();
            U.Lang = Cfg.Language == "zh-TW" ? "zh-TW" : "en";

            Text = U.T("Mello 桌面看板");
            Font = U.UiFont;
            Icon = U.AppIcon;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = true; MaximizeBox = true;
            ShowInTaskbar = Cfg.TaskbarIcon;
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(U.S(320), U.S(220));
            KeyPreview = true;
            RestoreBounds_();

            Theme.Current = Theme.Get(Cfg.Theme);
            host = new BoardPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false,
                AutoScroll = true, Padding = new Padding(U.S(6)),
            };
            host.Resize += (s, e) => FitColumns();
            BuildToolbar();
            BuildStatus();
            Controls.Add(host);
            Controls.Add(status);
            Controls.Add(bar);
            ApplyLook();

            BuildTray();

            saveTimer = new Timer { Interval = 800 };
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); SaveNow(); };
            backupTimer = new Timer { Interval = 90 * 1000 };
            backupTimer.Tick += (s, e) => { if (backupPending && Cfg.AutoBackup && Store.BackupRoot != null) TryBackup(false); };
            backupTimer.Start();
            remindTimer = new Timer { Interval = 30 * 1000 };
            remindTimer.Tick += (s, e) => { CheckAutoArchive(); CheckReminders(); RefreshCardsIfMinuteChanged(); };
            searchTimer = new Timer { Interval = 250 };
            searchTimer.Tick += (s, e) => { searchTimer.Stop(); RenderBoard(); };

            ResizeEnd += (s, e) => { SaveBounds(); Dirty(false); };
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.N) { NewNote(null); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.F) { searchBox.Focus(); e.Handled = true; }
            };
        }

        // ---------------------------------------------------------- 外觀與版面
        void RestoreBounds_()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int w = Cfg.W > 0 ? Cfg.W : U.S(840), h = Cfg.H > 0 ? Cfg.H : U.S(560);
            var r = new Rectangle(Cfg.X, Cfg.Y, w, h);
            bool visible = Cfg.X != -1 && Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(new Rectangle(r.X, r.Y, Math.Min(r.Width, 200), 60)));
            if (!visible) r = new Rectangle(wa.Right - w - U.S(24), wa.Top + U.S(24), w, h);
            Bounds = r;
        }

        void SaveBounds()
        {
            if (WindowState != FormWindowState.Normal) return;
            Cfg.X = Left; Cfg.Y = Top; Cfg.W = Width; Cfg.H = Height;
        }

        void ApplyLook()
        {
            var t = Theme.Current = Theme.Get(Cfg.Theme);
            var rdr = new ThemeRenderer(t);
            ToolStripManager.Renderer = rdr;
            bar.Renderer = rdr; status.Renderer = rdr;
            if (tray != null && tray.ContextMenuStrip != null) tray.ContextMenuStrip.Renderer = rdr;
            if (string.IsNullOrEmpty(Cfg.BoardColor)) { host.Back1 = t.Board; host.Back2 = t.Board2; }
            else { host.Back1 = U.ParseColor(Cfg.BoardColor, t.Board); host.Back2 = Color.Empty; }
            host.BackColor = host.Back1;
            host.Invalidate();
            if (filterBox != null) { t.ApplyTo(filterBox); t.ApplyTo(sortBox); t.ApplyTo(pinBox); t.ApplyTo(searchBox); }
            bar.Invalidate(); status.Invalidate();
            if (IsHandleCreated) NativeMethods.DarkTitleBar(Handle, t.Dark);
            NativeMethods.DarkScrollbars(host, t.Dark);
            double op = Math.Max(40, Math.Min(100, Cfg.Opacity)) / 100.0;
            Opacity = op;
        }

        void BuildToolbar()
        {
            bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(U.S(4), U.S(2), U.S(4), U.S(2)), Font = U.UiFont, ImageScalingSize = new Size(U.S(16), U.S(16)) };
            var add = new ToolStripButton(U.T("＋ 新便籤")) { Font = new Font(U.UiFont, FontStyle.Bold), ToolTipText = U.T("新增便籤 (Ctrl+N / 全域 Ctrl+Alt+N)") };
            add.Click += (s, e) => NewNote(null);
            var cats = new ToolStripButton(U.T("類別")) { ToolTipText = U.T("管理類別（新增、改名、顏色、順序）") };
            cats.Click += (s, e) => ManageCategories();

            filterBox = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = U.S(104), ToolTipText = U.T("篩選") };
            filterBox.Items.AddRange(FilterNames.Select(U.T).ToArray());
            filterBox.SelectedIndex = Math.Max(0, Array.IndexOf(FilterKeys, Cfg.Filter));
            filterBox.SelectedIndexChanged += (s, e) => { Cfg.Filter = FilterKeys[filterBox.SelectedIndex]; Dirty(false); RenderBoard(); };

            sortBox = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = U.S(96), ToolTipText = U.T("排序") };
            sortBox.Items.AddRange(SortNames.Select(U.T).ToArray());
            sortBox.SelectedIndex = Math.Max(0, Array.IndexOf(SortKeys, Cfg.Sort));
            sortBox.SelectedIndexChanged += (s, e) => { Cfg.Sort = SortKeys[sortBox.SelectedIndex]; Dirty(false); RenderBoard(); };

            searchBox = new ToolStripTextBox { AutoSize = false, Width = U.S(120), ToolTipText = U.T("搜尋標題／內容 (Ctrl+F)") };
            searchBox.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };

            pinBox = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = U.S(92), Alignment = ToolStripItemAlignment.Right, ToolTipText = U.T("視窗模式：釘在桌面＝待在所有視窗最底層，像桌面小工具") };
            pinBox.Items.AddRange(PinNames.Select(U.T).ToArray());
            pinBox.SelectedIndex = Math.Max(0, Array.IndexOf(PinKeys, Cfg.PinMode));
            pinBox.SelectedIndexChanged += (s, e) => { Cfg.PinMode = PinKeys[pinBox.SelectedIndex]; ApplyPin(); Dirty(false); };

            var settings = new ToolStripButton(U.T("設定")) { Alignment = ToolStripItemAlignment.Right };
            var archive = new ToolStripButton(U.T("封存")) { Alignment = ToolStripItemAlignment.Right, ToolTipText = U.T("查看與還原封存的卡片") };
            archive.Click += (s, e) => OpenArchive();
            settings.Click += (s, e) => OpenSettings();

            var backup = new ToolStripDropDownButton(U.T("備份")) { Alignment = ToolStripItemAlignment.Right };
            backup.DropDownItems.Add(U.T("立即備份到雲端資料夾"), null, (s, e) => TryBackup(true));
            backup.DropDownItems.Add(U.T("從備份載入…"), null, (s, e) => LoadFromBackup());
            backup.DropDownItems.Add(U.T("開啟備份資料夾"), null, (s, e) => OpenFolder(Store.BackupRoot));
            backup.DropDownItems.Add(U.T("開啟本機資料資料夾"), null, (s, e) => OpenFolder(Store.Dir));

            bar.Items.AddRange(new ToolStripItem[] {
                add, cats, new ToolStripSeparator(),
                new ToolStripLabel(U.T("篩選")), filterBox, new ToolStripLabel(U.T("排序")), sortBox,
                new ToolStripLabel(U.T("搜尋")), searchBox,
                settings, backup, archive, pinBox });
        }

        void BuildStatus()
        {
            status = new StatusStrip { SizingGrip = true, Font = U.SmallFont };
            statusLabel = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
            backupLabel = new ToolStripStatusLabel { TextAlign = ContentAlignment.MiddleRight };
            status.Items.Add(statusLabel);
            status.Items.Add(backupLabel);
        }

        void BuildTray()
        {
            tray = new NotifyIcon { Icon = U.TrayIcon, Text = U.T("Mello 桌面看板"), Visible = true };
            BuildTrayMenu();
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ToggleBoard(); };
        }

        void BuildTrayMenu()
        {
            var old = tray.ContextMenuStrip;
            var m = new ContextMenuStrip { Font = U.UiFont };
            m.Items.Add(U.T("顯示看板 (Ctrl+Alt+B)"), null, (s, e) => ShowBoard());
            m.Items.Add(U.T("新增便籤 (Ctrl+Alt+N)"), null, (s, e) => NewNote(null));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(U.T("立即備份"), null, (s, e) => TryBackup(true));
            autoStartItem = new ToolStripMenuItem(U.T("開機自動啟動")) { CheckOnClick = true, Checked = AutoStart };
            autoStartItem.Click += (s, e) => { AutoStart = autoStartItem.Checked; };
            m.Items.Add(autoStartItem);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(U.T("結束"), null, (s, e) => ExitApp());
            tray.ContextMenuStrip = m;
            if (old != null) old.Dispose();
        }

        /// 切換語系後重建工具列、系統匣選單與看板
        void RebuildChrome()
        {
            Text = U.T("Mello 桌面看板");
            SuspendLayout();
            Controls.Remove(bar); bar.Dispose();
            BuildToolbar();
            Controls.Add(bar);
            ResumeLayout(true);
            BuildTrayMenu();
            ApplyLook();
            RenderBoard();
            UpdateBackupLabel(null);
        }

        // ---------------------------------------------------------- 視窗行為
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                if (Store != null && Cfg.TaskbarIcon) cp.ExStyle |= 0x00040000;   // WS_EX_APPWINDOW：釘在桌面時也顯示在工作列
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.DarkTitleBar(Handle, Theme.Current.Dark);
            if (loaded) BeginInvoke(new Action(ApplyPin));   // 視窗重建後（例如切換工作列圖示）重新套用釘選
            try
            {
                NativeMethods.RegisterHotKey(Handle, 1, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.N);
                NativeMethods.RegisterHotKey(Handle, 2, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.B);
            }
            catch { }
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { NativeMethods.UnregisterHotKey(Handle, 1); NativeMethods.UnregisterHotKey(Handle, 2); } catch { }
            base.OnHandleDestroyed(e);
        }

        FormWindowState lastState = FormWindowState.Normal;
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == lastState) return;
            var prev = lastState;
            lastState = WindowState;
            // 從工作列還原時，先浮到最上層，離開後才沉回桌面
            if (loaded && prev == FormWindowState.Minimized && WindowState != FormWindowState.Minimized)
                BeginInvoke(new Action(BringUp));
        }

        void BringUp()
        {
            peek = true;
            try { NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOP, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE); } catch { }
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            // 點工作列圖示或點看板時，釘在桌面模式也暫時浮上來
            if (loaded && Cfg.PinMode == "desktop" && !peek) BeginInvoke(new Action(BringUp));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyPin();
            RenderBoard();
            loaded = true;
            BeginInvoke(new Action(StartupChecks));
        }

        void StartupChecks()
        {
            // 第一次：偵測 Google 雲端硬碟
            if (!Cfg.AskedBackup && string.IsNullOrEmpty(Cfg.BackupDir))
            {
                Cfg.AskedBackup = true;
                string gd = U.DetectGoogleDrive();
                if (gd != null && U.Ask(U.T("偵測到 Google 雲端硬碟：\n") + gd + U.T("\n\n要自動備份便籤到這裡嗎？（會建立 Mello 資料夾）\n之後可在「設定」更改。")))
                {
                    Cfg.BackupDir = gd; Cfg.AutoBackup = true;
                    backupPending = true;
                }
                Dirty(false);
            }
            Store.MigrateBackupFolder();
            MigrateAutoStart();
            // 雲端較新 → 詢問是否載入（多台電腦同步）
            var r = Store.PeekRemote();
            if (r != null)
            {
                if (string.CompareOrdinal(r.SavedAt ?? "", Store.Data.SavedAt ?? "") > 0 && r.SavedBy != Environment.MachineName)
                {
                    if (U.Ask(U.T("雲端備份比本機新：\n  來自電腦：") + r.SavedBy + U.T("\n  儲存時間：") + r.SavedAt +
                              U.T("\n  本機時間：") + (Store.Data.SavedAt ?? U.T("（無）")) + U.T("\n\n要載入雲端版本嗎？\n（本機目前的資料會先另存一份）")))
                    {
                        Store.ReplaceWith(r);
                        SyncToolbarFromCfg();
                        RenderBoard();
                    }
                    else Store.LastRemoteSavedAt = "";
                }
                else Store.LastRemoteSavedAt = r.SavedAt;
            }
            UpdateBackupLabel(null);
            CheckAutoArchive();
            CheckReminders();
            remindTimer.Start();
        }

        void SyncToolbarFromCfg()
        {
            filterBox.SelectedIndex = Math.Max(0, Array.IndexOf(FilterKeys, Cfg.Filter));
            sortBox.SelectedIndex = Math.Max(0, Array.IndexOf(SortKeys, Cfg.Sort));
        }

        void ApplyPin()
        {
            if (!IsHandleCreated) return;
            string m = Cfg.PinMode;
            TopMost = m == "top";
            if (m == "desktop")
            {
                IntPtr progman = IntPtr.Zero;
                try { progman = NativeMethods.FindWindow("Progman", null); } catch { }
                NativeMethods.SetOwner(Handle, progman);   // 按 Win+D 時不會被隱藏
                SendToBottom();
            }
            else NativeMethods.SetOwner(Handle, IntPtr.Zero);
        }

        void SendToBottom()
        {
            try { NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_BOTTOM, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE); } catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_WINDOWPOSCHANGING && loaded && !peek && Cfg.PinMode == "desktop" && !NativeMethods.OurAppActive())
            {
                try
                {
                    var wp = (NativeMethods.WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(NativeMethods.WINDOWPOS));
                    if ((wp.flags & NativeMethods.SWP_NOZORDER) == 0)
                    {
                        wp.hwndInsertAfter = NativeMethods.HWND_BOTTOM;
                        Marshal.StructureToPtr(wp, m.LParam, false);
                    }
                }
                catch { }
            }
            else if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == 1) NewNote(null);
                else if (id == 2) ToggleBoard();
            }
            else if (m.Msg == NativeMethods.WM_SHOWME && NativeMethods.WM_SHOWME != 0)
            {
                ShowBoard();
            }
            base.WndProc(ref m);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // 延遲判斷：焦點只是移到自己的對話框／選單／拖曳時，不要沉到底層
            if (sinkTimer == null)
            {
                sinkTimer = new Timer { Interval = 300 };
                sinkTimer.Tick += (s, ev) =>
                {
                    sinkTimer.Stop();
                    if (NativeMethods.OurAppActive()) return;
                    peek = false;
                    if (Cfg.PinMode == "desktop") SendToBottom();
                };
            }
            sinkTimer.Stop(); sinkTimer.Start();
        }

        public void ShowBoard()
        {
            peek = true;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            try { NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOP, 0, 0, 0, 0, NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE); } catch { }
            Activate();
        }

        void ToggleBoard()
        {
            if (Visible && WindowState != FormWindowState.Minimized && Form.ActiveForm == this) HideBoard();
            else ShowBoard();
        }

        void HideBoard()
        {
            if (Cfg.TaskbarIcon) WindowState = FormWindowState.Minimized;
            else Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideBoard();
                if (!hintShown && !Cfg.TaskbarIcon)
                {
                    hintShown = true;
                    tray.ShowBalloonTip(3000, U.T("Mello 仍在執行"), U.T("看板已收到系統匣。點系統匣圖示或按 Ctrl+Alt+B 叫回。"), ToolTipIcon.Info);
                }
                return;
            }
            SaveBounds();
            try { SaveNow(); } catch { }
            if (Cfg.AutoBackup && Store.BackupRoot != null) { try { Store.Backup(); } catch { } }
            tray.Visible = false;
            base.OnFormClosing(e);
        }

        void ExitApp()
        {
            exiting = true;
            foreach (var r in ReminderForm.Open.ToList()) r.Close();
            Close();
        }

        void MigrateAutoStart()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k == null || k.GetValue("DeskBoard") == null) return;
                    k.DeleteValue("DeskBoard", false);
                    k.SetValue("Mello", "\"" + Application.ExecutablePath + "\"");
                }
                if (autoStartItem != null) autoStartItem.Checked = true;
            }
            catch { }
        }

        bool AutoStart
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                        return k != null && k.GetValue("Mello") != null;
                }
                catch { return false; }
            }
            set
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    {
                        if (value) k.SetValue("Mello", "\"" + Application.ExecutablePath + "\"");
                        else k.DeleteValue("Mello", false);
                    }
                }
                catch (Exception ex) { U.Info(U.T("無法設定開機啟動：") + ex.Message); }
                if (autoStartItem != null) autoStartItem.Checked = AutoStart;
            }
        }

        // ---------------------------------------------------------- 儲存 / 備份
        public void Dirty(bool render)
        {
            saveTimer.Stop(); saveTimer.Start();
            if (render) RenderBoard();
        }

        void SaveNow()
        {
            try { Store.Save(); backupPending = true; }
            catch (Exception ex) { statusLabel.Text = U.T("儲存失敗：") + ex.Message; }
        }

        void TryBackup(bool manual)
        {
            if (Store.BackupRoot == null)
            {
                if (manual && U.Ask(U.T("尚未設定備份資料夾。要現在開啟設定嗎？"))) OpenSettings();
                return;
            }
            try
            {
                saveTimer.Stop(); Store.Save();
                string conflict = Store.Backup();
                backupPending = false;
                UpdateBackupLabel(null);
                if (conflict != null)
                    tray.ShowBalloonTip(6000, U.T("偵測到其他電腦的變更"), U.T("雲端上另一台電腦的版本已另存為：\n") + Path.GetFileName(conflict) + U.T("\n可用「備份 → 從備份載入」查看。"), ToolTipIcon.Warning);
                else if (manual)
                    tray.ShowBalloonTip(2000, U.T("備份完成"), Store.BackupRoot, ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                UpdateBackupLabel(U.T("備份失敗"));
                if (manual) U.Info(U.T("備份失敗：\n") + ex.Message);
            }
        }

        void UpdateBackupLabel(string err)
        {
            if (err != null) { backupLabel.Text = err; backupLabel.ForeColor = Color.Firebrick; return; }
            backupLabel.ForeColor = SystemColors.ControlText;
            if (Store.BackupRoot == null) backupLabel.Text = U.T("未設定雲端備份");
            else
            {
                var p = Path.Combine(Store.BackupRoot, "data.json");
                backupLabel.Text = File.Exists(p) ? U.T("上次備份 ") + File.GetLastWriteTime(p).ToString("MM/dd HH:mm") : U.T("備份：尚未執行");
            }
        }

        void LoadFromBackup()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = U.T("Mello 資料 (*.json)|*.json");
                ofd.Title = U.T("選擇要載入的備份");
                if (Store.BackupRoot != null && Directory.Exists(Store.BackupRoot)) ofd.InitialDirectory = Store.BackupRoot;
                else ofd.InitialDirectory = Store.Dir;
                using (var owner = new Form { TopMost = true, ShowInTaskbar = false, Size = new Size(1, 1), FormBorderStyle = FormBorderStyle.None, Opacity = 0 })
                {
                    owner.Show();
                    if (ofd.ShowDialog(owner) != DialogResult.OK) return;
                }
                try
                {
                    var d = Store.LoadFile(ofd.FileName);
                    if (!U.Ask(U.T("載入這個檔案？\n") + ofd.FileName + U.T("\n\n便籤 ") + d.Notes.Count + U.T(" 個，儲存於 ") + (d.SavedAt ?? "?") + U.T("（") + (d.SavedBy ?? "?") + U.T("）\n本機目前資料會先另存一份。"))) return;
                    Store.ReplaceWith(d);
                    RenderBoard();
                    backupPending = true;
                }
                catch (Exception ex) { U.Info(U.T("載入失敗：") + ex.Message); }
            }
        }

        static void OpenFolder(string p)
        {
            if (string.IsNullOrEmpty(p)) { U.Info(U.T("尚未設定備份資料夾。")); return; }
            try { Directory.CreateDirectory(p); Process.Start("explorer.exe", "\"" + p + "\""); } catch (Exception ex) { U.Info(ex.Message); }
        }

        // ---------------------------------------------------------- 畫面
        public IEnumerable<Note> VisibleNotes(string cat)
        {
            DateTime now = DateTime.Now, today = DateTime.Today;
            string q = searchBox == null ? "" : searchBox.Text.Trim();
            var list = Store.Data.Notes.Where(n => n.Category == cat && !n.Archived);
            if (!Cfg.ShowDone) list = list.Where(n => !n.Done);
            switch (Cfg.Filter)
            {
                case "open": list = list.Where(n => !n.Done); break;
                case "today": list = list.Where(n => { var d = U.ParseDue(n.Due); return d != null && d.Value.Date == today; }); break;
                case "overdue": list = list.Where(n => { var d = U.ParseDue(n.Due); return !n.Done && d != null && d.Value < now; }); break;
                case "week": list = list.Where(n => { var d = U.ParseDue(n.Due); return !n.Done && d != null && d.Value <= now.AddDays(7); }); break;
                case "high": list = list.Where(n => n.Priority >= 2); break;
            }
            if (q.Length > 0)
                list = list.Where(n => (n.Title ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                                    || (n.Body ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
            IOrderedEnumerable<Note> o;
            switch (Cfg.Sort)
            {
                case "due":
                    o = list.OrderBy(n => n.Done).ThenBy(n => U.ParseDue(n.Due) ?? DateTime.MaxValue).ThenByDescending(n => n.Priority); break;
                case "priority":
                    o = list.OrderBy(n => n.Done).ThenByDescending(n => n.Priority).ThenBy(n => U.ParseDue(n.Due) ?? DateTime.MaxValue); break;
                case "created":
                    o = list.OrderBy(n => n.Done).ThenByDescending(n => n.Created); break;
                default:
                    o = list.OrderBy(n => n.Order).ThenBy(n => n.Created); break;
            }
            return o;
        }

        int ColHeight()
        {
            return Math.Max(U.S(120), host.ClientSize.Height - host.Padding.Vertical - SystemInformation.HorizontalScrollBarHeight - U.S(12));
        }

        void FitColumns()
        {
            int h = ColHeight();
            foreach (Control c in host.Controls) if (c is ColumnPanel) c.Height = h;
        }

        public void RenderBoard()
        {
            if (host == null) return;
            var scroll = new Dictionary<string, int>();
            foreach (Control c in host.Controls)
            {
                var col = c as ColumnPanel;
                if (col != null) scroll[col.Cat.Name] = -col.List.AutoScrollPosition.Y;
            }
            int hx = -host.AutoScrollPosition.X;

            host.SuspendLayout();
            var old = host.Controls.Cast<Control>().ToList();
            host.Controls.Clear();
            foreach (var c in old) c.Dispose();

            int h = ColHeight();
            foreach (var cat in Store.Data.Categories)
            {
                var col = new ColumnPanel(this, cat, VisibleNotes(cat.Name).ToList(), U.S(Math.Max(170, Math.Min(500, Cfg.ColumnWidth))), h);
                host.Controls.Add(col);
            }
            var th = Theme.Current;
            var addCat = new Button
            {
                Text = U.T("＋ 新增類別"), Width = U.S(130), Height = U.S(36), FlatStyle = FlatStyle.Flat,
                ForeColor = th.AddCatText, BackColor = th.AddCatBack, Margin = new Padding(U.S(6)), Cursor = Cursors.Hand
            };
            addCat.FlatAppearance.BorderColor = U.Blend(th.AddCatBack, th.AddCatText, 0.35);
            addCat.Click += (s, e) => AddCategory();
            host.Controls.Add(addCat);
            host.ResumeLayout(true);

            foreach (Control c in host.Controls)
            {
                var col = c as ColumnPanel;
                int y;
                if (col != null && scroll.TryGetValue(col.Cat.Name, out y)) col.List.AutoScrollPosition = new Point(0, y);
            }
            host.AutoScrollPosition = new Point(hx, 0);
            UpdateStatus();
        }

        int lastMinute = -1;
        void RefreshCardsIfMinuteChanged()
        {
            int m = DateTime.Now.Minute / 5;
            if (m == lastMinute) return;
            lastMinute = m;
            foreach (Control c in host.Controls)
            {
                var col = c as ColumnPanel;
                if (col != null) foreach (Control card in col.List.Controls) card.Invalidate();
            }
            UpdateStatus();
        }

        void UpdateStatus()
        {
            DateTime now = DateTime.Now, today = DateTime.Today;
            var active = Store.Data.Notes.Where(n => !n.Archived).ToList();
            var open = active.Where(n => !n.Done).ToList();
            int overdue = open.Count(n => { var d = U.ParseDue(n.Due); return d != null && d.Value < now; });
            int dueToday = open.Count(n => { var d = U.ParseDue(n.Due); return d != null && d.Value.Date == today && d.Value >= now; });
            statusLabel.Text = string.Format(U.T("共 {0} 個便籤 · 未完成 {1} · 今天到期 {2} · 已逾期 {3}"), active.Count, open.Count, dueToday, overdue);
            statusLabel.ForeColor = overdue > 0 ? Color.Firebrick : SystemColors.ControlText;
            tray.Text = overdue > 0 ? (U.T("Mello：") + overdue + U.T(" 個已逾期")) : U.T("Mello 桌面看板");
        }

        // ---------------------------------------------------------- 便籤操作
        public Category FindCat(string name) { return Store.Data.Categories.FirstOrDefault(c => c.Name == name); }

        void EnsureCategory(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || FindCat(name) != null) return;
            Store.Data.Categories.Add(new Category { Name = name, Color = Theme.Current.Palette[Store.Data.Categories.Count % Theme.Current.Palette.Length] });
        }

        // ---------------------------------------------------------- 數量上限（WIP limit）
        public int OpenCount(string cat, Note except)
        {
            return Store.Data.Notes.Count(x => x.Category == cat && !x.Done && !x.Archived && x != except);
        }

        /// 這張卡片（以未完成狀態）放進 cat 會不會超過上限
        public bool IsFull(string cat, Note n)
        {
            var c = FindCat(cat);
            if (c == null || c.Limit <= 0) return false;
            if (n != null && n.Done) return false;
            return OpenCount(cat, n) >= c.Limit;
        }

        public void WarnFull(string cat)
        {
            var c = FindCat(cat);
            U.Warn(U.T("「") + cat + U.T("」最多只能放 ") + (c == null ? 0 : c.Limit) + U.T(" 張卡片。\n多工有害身體健康，先把手上的事情完成吧！"));
        }

        /// 檢查並警告；可以放就回傳 true
        public bool CanPlace(string cat, Note n)
        {
            if (!IsFull(cat, n)) return true;
            WarnFull(cat);
            return false;
        }

        /// 卡片進入某類別後的規則：進入完成類別 → 檢查清單全部打勾
        public string MyName { get { return string.IsNullOrWhiteSpace(Cfg.MyName) ? Environment.UserName : Cfg.MyName.Trim(); } }

        void AfterEnter(Note n)
        {
            if (!string.IsNullOrEmpty(Cfg.InProgressList) && n.Category == Cfg.InProgressList)
            {
                n.Assignee = MyName;
                n.StartedAt = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            if (!string.IsNullOrEmpty(Cfg.DoneList) && n.Category == Cfg.DoneList && n.Checklist != null)
                foreach (var ci in n.Checklist) ci.Done = true;
        }

        public void Unassign(Note n) { n.Assignee = null; n.StartedAt = null; Dirty(true); }

        // ---------------------------------------------------------- 封存（Archive）
        public int ArchiveList(string cat)
        {
            int cnt = 0;
            foreach (var n in Store.Data.Notes.Where(x => x.Category == cat && !x.Archived))
            {
                n.Archived = true; n.ArchivedAt = U.NowStr(); cnt++;
            }
            if (cnt > 0) Dirty(true);
            return cnt;
        }

        public void ArchiveListAsk(string cat)
        {
            int cnt = Store.Data.Notes.Count(x => x.Category == cat && !x.Archived);
            if (cnt == 0) return;
            if (!U.Ask(U.T("封存「") + cat + U.T("」裡的 ") + cnt + U.T(" 張卡片？\n之後可以從工具列的「封存」還原。"))) return;
            ArchiveList(cat);
        }

        public void ArchiveNote(Note n) { n.Archived = true; n.ArchivedAt = U.NowStr(); Dirty(true); }

        /// 每週五 15:00 之後自動封存完成類別（錯過的話，下次開啟時補做）
        void CheckAutoArchive()
        {
            if (!Cfg.AutoArchive || string.IsNullOrEmpty(Cfg.DoneList) || FindCat(Cfg.DoneList) == null) return;
            DateTime now = DateTime.Now;
            int back = ((int)now.DayOfWeek - (int)DayOfWeek.Friday + 7) % 7;
            DateTime due = now.Date.AddDays(-back).AddHours(15);
            if (due > now) due = due.AddDays(-7);
            DateTime last;
            if (DateTime.TryParseExact(Cfg.LastArchiveAt ?? "", "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out last) && last >= due) return;
            Cfg.LastArchiveAt = U.NowStr();
            int cnt = ArchiveList(Cfg.DoneList);
            Dirty(cnt > 0);
            if (cnt > 0)
                tray.ShowBalloonTip(5000, U.T("每週封存"), U.T("已封存「") + Cfg.DoneList + U.T("」的 ") + cnt + U.T(" 張卡片。"), ToolTipIcon.Info);
        }

        void OpenArchive()
        {
            using (var dlg = new ArchiveDialog(this)) dlg.ShowDialog();
            RenderBoard();
        }

        public void Restore(Note n)
        {
            if (FindCat(n.Category) == null) n.Category = Store.Data.Categories[0].Name;
            if (!CanPlace(n.Category, n)) return;
            n.Archived = false; n.ArchivedAt = null;
            n.Order = Store.Data.Notes.Where(x => x.Category == n.Category && !x.Archived && x != n).Select(x => x.Order).DefaultIfEmpty(0).Max() + 10;
            Dirty(true);
        }

        public void SetLimit(Category c)
        {
            var v = U.InputBox(U.T("數量上限"), c.Name + U.T("：最多幾張卡片？（0＝不限）"), c.Limit.ToString());
            if (v == null) return;
            int lim;
            if (!int.TryParse(v, out lim) || lim < 0) return;
            c.Limit = Math.Min(99, lim);
            Dirty(true);
        }

        public ColumnPanel ColumnAt(Point screen)
        {
            foreach (Control c in host.Controls)
            {
                var col = c as ColumnPanel;
                if (col != null && col.RectangleToScreen(col.ClientRectangle).Contains(screen)) return col;
            }
            return null;
        }

        public void NewNote(string cat)
        {
            var n = new Note { Category = cat ?? Store.Data.Categories[0].Name };
            if (cat != null && !CanPlace(cat, n)) return;
            if (Store.Data.Notes.Count > 0) n.Order = Store.Data.Notes.Where(x => x.Category == n.Category).Select(x => x.Order).DefaultIfEmpty(0).Max() + 10;
            using (var dlg = new NoteDialog(n, Store.Data.Categories, true))
            {
                dlg.CanSave = (c, done) => done || CanPlace(c, null);
                if (dlg.ShowDialog() != DialogResult.OK) return;
                dlg.ApplyTo(n);
                EnsureCategory(n.Category);
                AfterEnter(n);
                Store.Data.Notes.Add(n);
                Dirty(true);
            }
        }

        public void EditNote(Note n)
        {
            var oldDue = n.Due;
            var oldCat = n.Category;
            using (var dlg = new NoteDialog(n, Store.Data.Categories, false))
            {
                // 只有「進入」某類別（換類別、或從完成改回未完成）時才檢查上限
                dlg.CanSave = (c, done) => done || (c == n.Category && !n.Done) || CanPlace(c, n);
                var r = dlg.ShowDialog();
                if (dlg.DeleteRequested) { DeleteNote(n, false); return; }
                if (r != DialogResult.OK) return;
                dlg.ApplyTo(n);
                if (n.Category != oldCat) AfterEnter(n);
                if (n.Due != oldDue) ResetReminder(n);
                n.Updated = U.NowStr();
                EnsureCategory(n.Category);
                Dirty(true);
            }
        }

        static void ResetReminder(Note n) { n.RemindedPre = false; n.RemindedDue = false; n.SnoozeUntil = null; }

        public void DeleteNote(Note n, bool confirm)
        {
            if (confirm && !U.Ask(U.T("刪除便籤「") + (string.IsNullOrEmpty(n.Title) ? U.T("（無標題）") : n.Title) + U.T("」？"))) return;
            Store.Data.Notes.Remove(n);
            Dirty(true);
        }

        public void ToggleDone(Note n)
        {
            if (n.Done && IsFull(n.Category, new Note())) { WarnFull(n.Category); return; }
            n.Done = !n.Done; n.Updated = U.NowStr();
            Dirty(true);
        }

        public void SetPriority(Note n, int p) { n.Priority = p; n.Updated = U.NowStr(); Dirty(true); }
        public void SetColor(Note n, string c) { if (c == null) return; n.Color = c; n.Updated = U.NowStr(); Dirty(true); }
        public void SetDue(Note n, DateTime? d)
        {
            n.Due = d == null ? null : U.FmtDue(d.Value);
            ResetReminder(n); n.Updated = U.NowStr(); Dirty(true);
        }

        public void MoveNote(string id, string cat, string beforeId)
        {
            var n = Store.Data.Notes.FirstOrDefault(x => x.Id == id);
            if (n == null) return;
            if (n.Category != cat && !CanPlace(cat, n)) { RenderBoard(); return; }
            var ordered = Store.Data.Notes.Where(x => x.Category == cat && x != n && !x.Archived).OrderBy(x => x.Order).ThenBy(x => x.Created).ToList();
            int idx = beforeId == null ? ordered.Count : ordered.FindIndex(x => x.Id == beforeId);
            if (idx < 0) idx = ordered.Count;
            ordered.Insert(idx, n);
            for (int i = 0; i < ordered.Count; i++) ordered[i].Order = i * 10;
            bool entered = n.Category != cat;
            n.Category = cat;
            if (entered) AfterEnter(n);
            n.Updated = U.NowStr();
            Dirty(true);
        }

        public void MoveToCategory(Note n, string cat) { MoveNote(n.Id, cat, null); }

        // ---------------------------------------------------------- 類別操作
        void AddCategory()
        {
            var name = U.InputBox(U.T("新增類別"), U.T("類別名稱："), "");
            if (string.IsNullOrEmpty(name)) return;
            if (FindCat(name) != null) { U.Info(U.T("已有同名類別。")); return; }
            EnsureCategory(name);
            Dirty(true);
        }

        public void RenameCategory(Category c)
        {
            var name = U.InputBox(U.T("重新命名類別"), U.T("新名稱："), c.Name);
            if (string.IsNullOrEmpty(name) || name == c.Name) return;
            if (FindCat(name) != null) { U.Info(U.T("已有同名類別。")); return; }
            foreach (var n in Store.Data.Notes.Where(x => x.Category == c.Name)) n.Category = name;
            if (Cfg.DoneList == c.Name) Cfg.DoneList = name;
            if (Cfg.InProgressList == c.Name) Cfg.InProgressList = name;
            c.Name = name;
            Dirty(true);
        }

        public void RecolorCategory(Category c)
        {
            var col = U.PickColor(c.Color);
            if (col == null) return;
            c.Color = col; Dirty(true);
        }

        public void DeleteCategory(Category c)
        {
            if (Store.Data.Categories.Count <= 1) { U.Info(U.T("至少要保留一個類別。")); return; }
            var target = Store.Data.Categories.First(x => x != c);
            int cnt = Store.Data.Notes.Count(x => x.Category == c.Name);
            string msg = U.T("刪除類別「") + c.Name + U.T("」？") + (cnt > 0 ? U.T("\n其中 ") + cnt + U.T(" 個便籤會移到「") + target.Name + U.T("」。") : "");
            if (!U.Ask(msg)) return;
            foreach (var n in Store.Data.Notes.Where(x => x.Category == c.Name)) n.Category = target.Name;
            if (Cfg.DoneList == c.Name) Cfg.DoneList = null;
            if (Cfg.InProgressList == c.Name) Cfg.InProgressList = null;
            Store.Data.Categories.Remove(c);
            Dirty(true);
        }

        public void ShiftCategory(Category c, int delta)
        {
            var l = Store.Data.Categories;
            int i = l.IndexOf(c), j = i + delta;
            if (i < 0 || j < 0 || j >= l.Count) return;
            l.RemoveAt(i); l.Insert(j, c);
            Dirty(true);
        }

        void ManageCategories()
        {
            using (var dlg = new CategoryDialog(this)) dlg.ShowDialog();
            Dirty(true);
        }

        void OpenSettings()
        {
            using (var dlg = new SettingsDialog(Cfg, AutoStart, Store.Data.Categories))
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                if (dlg.AutoStartChoice != AutoStart) AutoStart = dlg.AutoStartChoice;
                if (U.Lang != Cfg.Language) { U.Lang = Cfg.Language; RebuildChrome(); }
                if (ShowInTaskbar != Cfg.TaskbarIcon)
                {
                    ShowInTaskbar = Cfg.TaskbarIcon;          // 會重建視窗
                    if (!Cfg.TaskbarIcon && WindowState == FormWindowState.Minimized) { WindowState = FormWindowState.Normal; Hide(); }
                }
                ApplyLook();
                Dirty(true);
                UpdateBackupLabel(null);
                Store.MigrateBackupFolder();
                if (Store.BackupRoot != null && Cfg.AutoBackup) { var r = Store.PeekRemote(); if (r == null) TryBackup(false); else if (Store.LastRemoteSavedAt == null) Store.LastRemoteSavedAt = ""; }
            }
        }

        // ---------------------------------------------------------- 提醒
        void CheckReminders()
        {
            DateTime now = DateTime.Now;
            var fire = new List<Tuple<Note, string>>();
            foreach (var n in Store.Data.Notes)
            {
                if (n.Done || n.Archived) continue;
                var d = U.ParseDue(n.Due);
                if (d == null) continue;
                DateTime due = d.Value;
                if (!string.IsNullOrEmpty(n.SnoozeUntil))
                {
                    var sz = U.ParseDue(n.SnoozeUntil);
                    if (sz != null && now < sz.Value) continue;
                    n.SnoozeUntil = null;
                    fire.Add(Tuple.Create(n, due <= now ? U.T("稍後提醒 · 已到期") : U.T("稍後提醒 · 即將到期")));
                    continue;
                }
                if (!n.RemindedDue && now >= due)
                {
                    n.RemindedDue = true; n.RemindedPre = true;
                    fire.Add(Tuple.Create(n, (now - due).TotalMinutes > 5 ? U.T("已逾期 ") + U.Span(now - due) : U.T("已到期！")));
                }
                else if (!n.RemindedPre && Cfg.RemindBeforeMin > 0 && now >= due.AddMinutes(-Cfg.RemindBeforeMin) && now < due)
                {
                    n.RemindedPre = true;
                    fire.Add(Tuple.Create(n, U.T("即將到期（剩 ") + U.Span(due - now) + U.T("）")));
                }
            }
            if (fire.Count == 0) return;
            Dirty(false);
            try { SystemSounds.Exclamation.Play(); } catch { }
            int room = Math.Max(0, 4 - ReminderForm.Open.Count);
            if (fire.Count > room)
            {
                foreach (var f in fire.Take(Math.Max(0, room - 1))) new ReminderForm(this, f.Item1, f.Item2).Show();
                int rest = fire.Count - Math.Max(0, room - 1);
                tray.ShowBalloonTip(8000, U.T("Mello 到期提醒"), U.T("還有 ") + rest + U.T(" 個便籤到期或即將到期，打開看板查看。"), ToolTipIcon.Warning);
            }
            else foreach (var f in fire) new ReminderForm(this, f.Item1, f.Item2).Show();
            UpdateStatus();
            RefreshCardsNow();
        }

        void RefreshCardsNow() { lastMinute = -1; RefreshCardsIfMinuteChanged(); }

        public void Snooze(Note n, int minutes)
        {
            n.SnoozeUntil = U.FmtDue(DateTime.Now.AddMinutes(minutes));
            Dirty(false);
        }

        public void OpenFromReminder(Note n)
        {
            ShowBoard();
            if (Store.Data.Notes.Contains(n)) EditNote(n);
        }
    }

    // ================================================================ 類別欄
    public class ColumnPanel : Panel
    {
        public Category Cat;
        public FlowLayoutPanel List;
        BoardForm board;
        Panel header;
        List<Note> notes;
        const string Prefix = "MelloNote:";
        Color normalBack = Theme.Current.Column;

        public ColumnPanel(BoardForm b, Category cat, List<Note> notes, int width, int height)
        {
            board = b; Cat = cat; this.notes = notes;
            Width = width; Height = height;
            Margin = new Padding(U.S(5));
            Padding = new Padding(U.S(4));
            BackColor = normalBack;
            DoubleBuffered = true;

            header = new Panel { Dock = DockStyle.Top, Height = U.S(34), Cursor = Cursors.Hand };
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(header, true, null);
            header.Paint += PaintHeader;
            header.MouseUp += (s, e) => { if (e.Button == MouseButtons.Right) HeaderMenu().Show(header, e.Location); };
            header.DoubleClick += (s, e) => board.RenameCategory(Cat);

            var add = new Label
            {
                Text = U.T("＋"), Dock = DockStyle.Right, Width = U.S(32), TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(U.UiFont.FontFamily, 12f, FontStyle.Bold), Cursor = Cursors.Hand, BackColor = Color.Transparent,
                ForeColor = !Theme.Current.HeaderPlus.IsEmpty ? Theme.Current.HeaderPlus
                          : (Theme.Current.Dark || Theme.Current.HeaderStyle == "gloss") ? Theme.Current.BarText : U.TextOn(U.ParseColor(cat.Color, Color.Gray))
            };
            new ToolTip().SetToolTip(add, U.T("在「") + cat.Name + U.T("」新增便籤"));
            add.Click += (s, e) => board.NewNote(Cat.Name);
            header.Controls.Add(add);

            List = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Padding = new Padding(0, U.S(4), 0, U.S(4)), BackColor = normalBack
            };
            Controls.Add(List);
            Controls.Add(header);
            header.BackColor = normalBack;
            NativeMethods.DarkScrollbars(List, Theme.Current.Dark);
            if (Theme.Current.ColumnRadius > 0)
                using (var rp = U.RoundRect(new Rectangle(0, 0, width, height), U.S(Theme.Current.ColumnRadius))) Region = new Region(rp);
            if (Theme.Current.Bevel) Padding = new Padding(U.S(5));

            int cardW = width - Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - U.S(6);
            List.SuspendLayout();
            foreach (var n in notes)
            {
                var card = new CardControl(board, n, cardW);
                card.Margin = new Padding(U.S(2), U.S(3), 0, U.S(3));
                WireDrop(card);
                List.Controls.Add(card);
            }
            if (notes.Count == 0)
            {
                var hint = new Label
                {
                    Text = U.T("（沒有便籤，按 ＋ 新增或拖曳到這裡）"), AutoSize = false, Width = cardW, Height = U.S(48),
                    ForeColor = Theme.Current.Hint, TextAlign = ContentAlignment.MiddleCenter, Font = U.SmallFont
                };
                WireDrop(hint);
                List.Controls.Add(hint);
            }
            List.ResumeLayout();
            WireDrop(List); WireDrop(this); WireDrop(header);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!Theme.Current.Bevel) return;
            // Winamp 風格立體邊框
            var g = e.Graphics;
            int w = Width - 1, h = Height - 1;
            using (var hi = new Pen(Color.FromArgb(96, 96, 116))) { g.DrawLine(hi, 0, 0, w, 0); g.DrawLine(hi, 0, 0, 0, h); }
            using (var lo = new Pen(Color.FromArgb(10, 10, 14))) { g.DrawLine(lo, 0, h, w, h); g.DrawLine(lo, w, 0, w, h); }
            using (var mid = new Pen(Color.FromArgb(58, 58, 72))) { g.DrawLine(mid, 1, h - 1, w - 1, h - 1); g.DrawLine(mid, w - 1, 1, w - 1, h - 1); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Theme.Current.ColumnRadius > 0 && Width > 0 && Height > 0)
                using (var rp = U.RoundRect(new Rectangle(0, 0, Width, Height), U.S(Theme.Current.ColumnRadius))) Region = new Region(rp);
            if (Theme.Current.Bevel) Invalidate();
        }

        void PaintHeader(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var th = Theme.Current;
            Func<string, Color> C = h => ColorTranslator.FromHtml(h);
            var c = U.ParseColor(Cat.Color, Color.Gray);
            var r = new Rectangle(0, 0, header.Width - 1, header.Height - 2);
            Color fg;
            int textX = U.S(10);
            Color countC = Color.Empty;
            using (var p = U.RoundRect(r, U.S(th.HeaderRadius)))
            {
                switch (th.HeaderStyle)
                {
                    case "dot":
                    {
                        using (var b = new SolidBrush(U.Blend(th.Column, Color.White, 0.06))) g.FillPath(b, p);
                        int d = U.S(10);
                        using (var b = new SolidBrush(c)) g.FillEllipse(b, U.S(10), (header.Height - d) / 2, d, d);
                        using (var pen = new Pen(U.Blend(c, th.Column, 0.4), U.S(2))) g.DrawLine(pen, U.S(8), r.Bottom, r.Right - U.S(8), r.Bottom);
                        fg = th.BarText; textX = U.S(26);
                        break;
                    }
                    case "lcd":
                    {
                        // Winamp 風格：黑色 LCD 面板 + 內凹邊框 + 綠字
                        var lcd = new Rectangle(0, U.S(2), header.Width - 1, header.Height - U.S(5));
                        using (var b = new SolidBrush(Color.Black)) g.FillRectangle(b, lcd);
                        using (var dark = new Pen(Color.FromArgb(14, 14, 18))) { g.DrawLine(dark, lcd.X, lcd.Y, lcd.Right, lcd.Y); g.DrawLine(dark, lcd.X, lcd.Y, lcd.X, lcd.Bottom); }
                        using (var light = new Pen(Color.FromArgb(110, 110, 130))) { g.DrawLine(light, lcd.X, lcd.Bottom, lcd.Right, lcd.Bottom); g.DrawLine(light, lcd.Right, lcd.Y, lcd.Right, lcd.Bottom); }
                        using (var b = new SolidBrush(c)) g.FillRectangle(b, U.S(7), lcd.Y + U.S(7), U.S(4), lcd.Height - U.S(14));
                        fg = th.Accent; countC = Color.FromArgb(240, 192, 0); textX = U.S(18);
                        break;
                    }
                    case "gloss":
                    {
                        // Y2K 銀色鉻面：一律銀色膠囊，類別色用圓點表示
                        Theme.FillGloss(g, p, r, U.ParseColor("#C3C9D3", Color.Silver));
                        using (var pen = new Pen(th.Accent, 1.5f)) g.DrawPath(pen, p);
                        int d = U.S(11);
                        var dot = new Rectangle(U.S(10), (header.Height - d) / 2, d, d);
                        using (var dp = new GraphicsPath()) { dp.AddEllipse(dot); Theme.FillGloss(g, dp, dot, c); }
                        using (var pen = new Pen(U.Blend(c, Color.Black, 0.35))) g.DrawEllipse(pen, dot);
                        fg = th.BarText; textX = U.S(27);
                        break;
                    }
                    case "ios":
                    {
                        // iOS：白底、粗體標題、彩色小圖示、細分隔線
                        int d = U.S(16);
                        var icon = new Rectangle(U.S(8), (header.Height - d) / 2, d, d);
                        using (var ip = U.RoundRect(icon, U.S(4))) using (var b = new SolidBrush(c)) g.FillPath(b, ip);
                        using (var pen = new Pen(C("#E5E5EA"))) g.DrawLine(pen, U.S(8), r.Bottom, r.Right - U.S(8), r.Bottom);
                        fg = C("#1C1C1E"); countC = th.Hint; textX = U.S(30);
                        break;
                    }
                    default:
                        using (var b = new SolidBrush(c)) g.FillPath(b, p);
                        fg = U.TextOn(c);
                        break;
                }
            }
            int open = notes.Count(n => !n.Done);
            string cnt = open + (notes.Count != open ? "/" + notes.Count : "");
            if (Cat.Limit > 0)
            {
                int all = board.OpenCount(Cat.Name, null);
                cnt = all + "/" + Cat.Limit + (all >= Cat.Limit ? U.T(" · 已滿") : "");
            }
            var area = new Rectangle(textX, 0, header.Width - textX - U.S(38), header.Height);
            const TextFormatFlags hf = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (countC.IsEmpty)
                TextRenderer.DrawText(g, Cat.Name + "  " + cnt, U.HeaderFont, area, fg, hf);
            else
            {
                var cw = TextRenderer.MeasureText(cnt, U.HeaderFont).Width;
                var nameR = new Rectangle(area.X, 0, Math.Max(10, area.Width - cw - U.S(4)), header.Height);
                var nw = Math.Min(nameR.Width, TextRenderer.MeasureText(Cat.Name, U.HeaderFont).Width);
                TextRenderer.DrawText(g, Cat.Name, U.HeaderFont, nameR, fg, hf);
                TextRenderer.DrawText(g, cnt, U.HeaderFont, new Rectangle(area.X + nw + U.S(4), 0, cw + U.S(4), header.Height), countC, hf);
            }
        }

        ContextMenuStrip HeaderMenu()
        {
            var m = new ContextMenuStrip { Font = U.UiFont };
            m.Items.Add(U.T("在此新增便籤"), null, (s, e) => board.NewNote(Cat.Name));
            m.Items.Add(U.T("重新命名…"), null, (s, e) => board.RenameCategory(Cat));
            m.Items.Add(U.T("變更顏色…"), null, (s, e) => board.RecolorCategory(Cat));
            m.Items.Add(U.T("設定數量上限…") + (Cat.Limit > 0 ? "  (" + Cat.Limit + ")" : ""), null, (s, e) => board.SetLimit(Cat));
            m.Items.Add(U.T("往左移"), null, (s, e) => board.ShiftCategory(Cat, -1));
            m.Items.Add(U.T("往右移"), null, (s, e) => board.ShiftCategory(Cat, 1));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(U.T("封存這一欄的所有卡片…"), null, (s, e) => board.ArchiveListAsk(Cat.Name));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(U.T("刪除類別…"), null, (s, e) => board.DeleteCategory(Cat));
            return m;
        }

        void WireDrop(Control c)
        {
            c.AllowDrop = true;
            c.DragEnter += OnDragOver;
            c.DragOver += OnDragOver;
            c.DragLeave += (s, e) => SetHot(false);
            c.DragDrop += OnDrop;
        }

        static string DragId(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.UnicodeText)) return null;
            var s = e.Data.GetData(DataFormats.UnicodeText) as string;
            return s != null && s.StartsWith(Prefix) ? s.Substring(Prefix.Length) : null;
        }

        void OnDragOver(object sender, DragEventArgs e)
        {
            var id = DragId(e);
            if (id == null) { e.Effect = DragDropEffects.None; return; }
            var n = board.Store.Data.Notes.FirstOrDefault(x => x.Id == id);
            if (n != null && n.Category != Cat.Name && board.IsFull(Cat.Name, n))
            {
                e.Effect = DragDropEffects.None;   // 已滿：禁止拖入
                SetHot(true, true);
                return;
            }
            e.Effect = DragDropEffects.Move; SetHot(true);
        }

        void SetHot(bool hot) { SetHot(hot, false); }
        void SetHot(bool hot, bool blocked)
        {
            var c = !hot ? normalBack : blocked ? U.Blend(normalBack, Color.FromArgb(229, 57, 53), 0.22) : Theme.Current.ColumnHot;
            if (BackColor != c) { BackColor = c; List.BackColor = c; header.BackColor = c; header.Invalidate(); }
        }

        void OnDrop(object sender, DragEventArgs e)
        {
            SetHot(false);
            var id = DragId(e);
            if (id == null) return;
            var pt = List.PointToClient(new Point(e.X, e.Y));
            string before = null;
            foreach (Control c in List.Controls)
            {
                var card = c as CardControl;
                if (card == null || card.Note.Id == id) continue;
                if (pt.Y < card.Top + card.Height / 2) { before = card.Note.Id; break; }
            }
            var target = Cat.Name;
            board.BeginInvoke(new Action(() => board.MoveNote(id, target, before)));
        }

        public static string MakeDragData(Note n) { return Prefix + n.Id; }
    }

    // ================================================================ 便籤卡片
    public class CardControl : Control
    {
        public Note Note;
        BoardForm board;
        bool hover;
        Point downPt;
        bool down;
        const TextFormatFlags WrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

        public CardControl(BoardForm b, Note n, int width)
        {
            board = b; Note = n;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Width = width;
            Height = Measure(n, width);
            Cursor = Cursors.Hand;
            var tip = new ToolTip { InitialDelay = 700 };
            tip.SetToolTip(this, BuildTip(n));
        }

        static string BuildTip(Note n)
        {
            var sb = new StringBuilder();
            sb.Append(string.IsNullOrEmpty(n.Title) ? U.T("（無標題）") : n.Title);
            sb.Append(U.T("\n重要性：")).Append(U.T(U.PriorityNames[Math.Max(0, Math.Min(3, n.Priority))]));
            var d = U.ParseDue(n.Due);
            if (d != null) sb.Append(U.T("\n到期：")).Append(d.Value.ToString("yyyy/M/d (ddd) HH:mm", U.Cul));
            if (n.Checklist != null && n.Checklist.Count > 0)
            {
                sb.Append("\n");
                foreach (var ci in n.Checklist) sb.Append("\n").Append(ci.Done ? "[x] " : "[ ] ").Append(ci.Text);
            }
            if (!string.IsNullOrEmpty(n.Assignee)) sb.Append(U.T("\n負責人：")).Append(n.Assignee);
            if (!string.IsNullOrEmpty(n.StartedAt)) sb.Append(U.T("\n開始：")).Append(n.StartedAt);
            sb.Append(U.T("\n建立：")).Append(n.Created);
            sb.Append(U.T("\n\n雙擊編輯 · 拖曳移動 · 右鍵選單"));
            return sb.ToString();
        }

        struct Lay { public Rectangle Title, Body, Check, Assign, Footer; public int Height; public string TitleText, BodyText; }

        static Lay CalcLayout(Note n, int width)
        {
            var l = new Lay();
            int pad = U.S(9), left = U.S(13);
            int inner = Math.Max(U.S(40), width - left - pad);
            l.TitleText = string.IsNullOrEmpty(n.Title) ? "" : n.Title;
            l.BodyText = (n.Body ?? "").Trim();
            if (l.TitleText.Length == 0 && l.BodyText.Length == 0) l.TitleText = U.T("（空白便籤）");
            int y = pad;
            if (l.TitleText.Length > 0)
            {
                int th = TextRenderer.MeasureText(l.TitleText, U.TitleFont, new Size(inner, int.MaxValue), WrapFlags).Height;
                th = Math.Min(th, U.TitleFont.Height * 3);
                l.Title = new Rectangle(left, y, inner, th);
                y += th;
            }
            if (l.BodyText.Length > 0)
            {
                if (l.TitleText.Length > 0) y += U.S(3);
                int bh = TextRenderer.MeasureText(l.BodyText, U.BodyFont, new Size(inner, int.MaxValue), WrapFlags).Height;
                bh = Math.Min(bh, U.BodyFont.Height * 5);
                l.Body = new Rectangle(left, y, inner, bh);
                y += bh;
            }
            if (n.Checklist != null && n.Checklist.Count > 0)
            {
                y += U.S(5);
                l.Check = new Rectangle(left, y, inner, U.SmallFont.Height + U.S(2));
                y += l.Check.Height;
            }
            if (!string.IsNullOrEmpty(n.Assignee) || !string.IsNullOrEmpty(n.StartedAt))
            {
                y += U.S(5);
                l.Assign = new Rectangle(left, y, inner, Math.Max(U.S(16), U.SmallFont.Height + U.S(2)));
                y += l.Assign.Height;
            }
            bool footer = U.ParseDue(n.Due) != null || n.Priority >= 2 || n.Done || n.Priority == 0;
            if (footer)
            {
                y += U.S(6);
                l.Footer = new Rectangle(left, y, inner, U.SmallFont.Height + U.S(4));
                y += l.Footer.Height;
            }
            l.Height = y + pad;
            return l;
        }

        public static int Measure(Note n, int width) { return CalcLayout(n, width).Height; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var n = Note;
            var l = CalcLayout(n, Width);
            var th = Theme.Current;
            var baseC = U.ParseColor(n.Color, U.ParseColor(th.Palette[0], Color.LightYellow));
            var bg = th.CardBack(baseC, n.Done);
            int rad = U.S(th.CardRadius);

            // 陰影
            var shadowC = th.Glossy ? U.Blend(th.Accent, Color.Black, 0.3) : Color.Black;
            using (var sp = U.RoundRect(new Rectangle(1, 2, Width - 2, Height - 3), rad))
            using (var sb = new SolidBrush(Color.FromArgb(th.ShadowAlpha, shadowC))) g.FillPath(sb, sp);
            var cardR = new Rectangle(0, 0, Width - 2, Height - 3);
            using (var path = U.RoundRect(cardR, rad))
            {
                if (th.Glossy) Theme.FillGloss(g, path, cardR, bg);
                else using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                if (th.Dark && !n.Done)
                {
                    var st = g.Save(); g.SetClip(path);
                    using (var b = new SolidBrush(baseC)) g.FillRectangle(b, 0, 0, Width, U.S(3));
                    g.Restore(st);
                }
                Color border;
                if (hover) border = th.Dark ? U.Blend(baseC, Color.White, 0.3) : (th.Glossy ? th.Accent : U.Blend(bg, th.Accent, 0.6));
                else border = th.Dark ? U.Blend(bg, Color.White, 0.10) : (th.Glossy ? U.Blend(bg, th.Accent, 0.45) : U.Blend(bg, Color.Black, 0.12));
                if (hover || th.CardBorder)
                    using (var p = new Pen(border, hover ? 2f : (th.Glossy ? 1.5f : 1f))) g.DrawPath(p, path);
            }
            // 重要性色條
            {
                var pc = U.PriorityColor(n.Priority);
                if (n.Done) pc = Color.FromArgb(170, 170, 170);
                using (var sp = U.RoundRect(new Rectangle(U.S(4), U.S(7), U.S(4), Height - U.S(17)), U.S(2)))
                using (var b = new SolidBrush(pc)) g.FillPath(b, sp);
            }

            var fg = n.Done ? U.Blend(U.TextOn(bg), bg, 0.45) : U.TextOn(bg);
            if (l.TitleText.Length > 0)
                TextRenderer.DrawText(g, l.TitleText, n.Done ? U.TitleDoneFont : U.TitleFont, l.Title, fg, WrapFlags | TextFormatFlags.EndEllipsis);
            if (l.BodyText.Length > 0)
                TextRenderer.DrawText(g, l.BodyText, U.BodyFont, l.Body, U.Blend(fg, bg, 0.18), WrapFlags | TextFormatFlags.EndEllipsis);

            if (l.Assign.Height > 0)
            {
                int x = l.Assign.X;
                if (!string.IsNullOrEmpty(n.Assignee))
                {
                    // 頭像：名字縮寫的小圓
                    int d = U.S(16);
                    var av = new Rectangle(x, l.Assign.Y + (l.Assign.Height - d) / 2, d, d);
                    var avC = AvatarColor(n.Assignee);
                    using (var b = new SolidBrush(avC)) g.FillEllipse(b, av);
                    TextRenderer.DrawText(g, Initials(n.Assignee), U.SmallBold, av, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    x = av.Right + U.S(4);
                }
                string at = n.Assignee ?? "";
                DateTime sd;
                if (DateTime.TryParseExact(n.StartedAt ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out sd))
                    at += (at.Length > 0 ? " · " : "") + U.T("開始 ") + sd.ToString("M/d (ddd)", U.Cul);
                TextRenderer.DrawText(g, at, U.SmallFont, new Rectangle(x, l.Assign.Y, l.Assign.Right - x, l.Assign.Height), U.Blend(fg, bg, 0.3),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (l.Check.Height > 0)
            {
                int total = n.Checklist.Count, done = n.Checklist.Count(ci => ci.Done);
                bool all = done == total;
                var green = Theme.Readable(Color.FromArgb(46, 160, 67), bg);
                var dim = U.Blend(fg, bg, 0.35);
                int box = U.S(11);
                var br = new Rectangle(l.Check.X, l.Check.Y + (l.Check.Height - box) / 2, box, box);
                using (var bp = U.RoundRect(br, U.S(2)))
                {
                    if (all) using (var b = new SolidBrush(green)) g.FillPath(b, bp);
                    using (var pen = new Pen(all ? green : dim, 1.3f)) g.DrawPath(pen, bp);
                }
                using (var pen = new Pen(all ? Color.White : dim, 1.6f))
                    g.DrawLines(pen, new[] { new Point(br.X + box / 5, br.Y + box / 2), new Point(br.X + box / 2 - 1, br.Bottom - box / 4), new Point(br.Right - box / 5, br.Y + box / 4) });
                string txt = done + "/" + total;
                var tw = TextRenderer.MeasureText(txt, U.SmallBold).Width;
                TextRenderer.DrawText(g, txt, U.SmallBold, new Rectangle(br.Right + U.S(3), l.Check.Y, tw + U.S(2), l.Check.Height), all ? green : dim,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                int bx = br.Right + U.S(6) + tw, bw = l.Check.Right - bx;
                if (bw > U.S(20))
                {
                    var track = new Rectangle(bx, l.Check.Y + l.Check.Height / 2 - U.S(2), bw, U.S(4));
                    using (var tp = U.RoundRect(track, U.S(2))) using (var b = new SolidBrush(U.Blend(fg, bg, 0.82))) g.FillPath(b, tp);
                    int fw = (int)Math.Round(track.Width * (double)done / total);
                    if (fw > U.S(3))
                        using (var fp = U.RoundRect(new Rectangle(track.X, track.Y, fw, track.Height), U.S(2))) using (var b = new SolidBrush(all ? green : U.Blend(green, bg, 0.25))) g.FillPath(b, fp);
                }
            }

            if (l.Footer.Height > 0)
            {
                int right = l.Footer.Right;
                // 右側標籤
                string tag = null; Color tagC = Color.Empty;
                if (n.Done) { tag = U.T("已完成"); tagC = Color.FromArgb(67, 160, 71); }
                else if (n.Priority == 3) { tag = U.T("緊急"); tagC = U.PriorityColor(3); }
                else if (n.Priority == 2) { tag = U.T("重要"); tagC = U.PriorityColor(2); }
                else if (n.Priority == 0) { tag = U.T("低"); tagC = U.PriorityColor(0); }
                if (tag != null)
                {
                    var ts = TextRenderer.MeasureText(tag, U.SmallBold);
                    var tr = new Rectangle(right - ts.Width - U.S(6), l.Footer.Y, ts.Width + U.S(6), l.Footer.Height);
                    using (var tp = U.RoundRect(tr, U.S(4))) using (var tb = new SolidBrush(tagC)) g.FillPath(tb, tp);
                    TextRenderer.DrawText(g, tag, U.SmallBold, tr, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    right = tr.X - U.S(4);
                }
                Color dc; bool bold;
                string due = U.DueText(n, out dc, out bold);
                if (due != null)
                {
                    if (dc.IsEmpty) dc = U.Blend(fg, bg, 0.3);
                    else dc = Theme.Readable(dc, bg);
                    TextRenderer.DrawText(g, due, bold ? U.SmallBold : U.SmallFont,
                        new Rectangle(l.Footer.X, l.Footer.Y, Math.Max(10, right - l.Footer.X), l.Footer.Height), dc,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        static string Initials(string name)
        {
            var parts = name.Trim().Split(new[] { ' ', '.', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
        }

        static Color AvatarColor(string name)
        {
            Color[] cs = { Color.FromArgb(66, 133, 244), Color.FromArgb(52, 168, 83), Color.FromArgb(251, 140, 0), Color.FromArgb(142, 36, 170), Color.FromArgb(0, 137, 123), Color.FromArgb(216, 27, 96) };
            int h = 0; foreach (var c in name) h = h * 31 + c;
            return cs[(h & 0x7fffffff) % cs.Length];
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { down = true; downPt = e.Location; }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!down || e.Button != MouseButtons.Left) return;
            var ds = SystemInformation.DragSize;
            if (Math.Abs(e.X - downPt.X) > ds.Width || Math.Abs(e.Y - downPt.Y) > ds.Height)
            {
                down = false;
                var result = DoDragDrop(ColumnPanel.MakeDragData(Note), DragDropEffects.Move);
                if (result == DragDropEffects.None)
                {
                    var col = board.ColumnAt(Cursor.Position);
                    if (col != null && col.Cat.Name != Note.Category && board.IsFull(col.Cat.Name, Note))
                    {
                        var cat = col.Cat.Name;
                        board.BeginInvoke(new Action(() => { board.RenderBoard(); board.WarnFull(cat); }));
                    }
                }
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            down = false;
            if (e.Button == MouseButtons.Right) BuildMenu().Show(this, e.Location);
        }
        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            down = false;
            var n = Note;
            board.BeginInvoke(new Action(() => board.EditNote(n)));
        }

        ContextMenuStrip BuildMenu()
        {
            var n = Note;
            var m = new ContextMenuStrip { Font = U.UiFont };
            m.Items.Add(U.T("編輯…"), null, (s, e) => board.EditNote(n));
            m.Items.Add(n.Done ? U.T("標記為未完成") : U.T("標記為完成"), null, (s, e) => board.ToggleDone(n));

            var pri = new ToolStripMenuItem(U.T("重要性"));
            for (int i = 3; i >= 0; i--)
            {
                int p = i;
                pri.DropDownItems.Add(new ToolStripMenuItem(U.T(U.PriorityNames[p]), null, (s, e) => board.SetPriority(n, p)) { Checked = n.Priority == p });
            }
            m.Items.Add(pri);

            var due = new ToolStripMenuItem(U.T("到期日"));
            due.DropDownItems.Add(U.T("今天 18:00"), null, (s, e) => board.SetDue(n, DateTime.Today.AddHours(18)));
            due.DropDownItems.Add(U.T("明天 09:00"), null, (s, e) => board.SetDue(n, DateTime.Today.AddDays(1).AddHours(9)));
            due.DropDownItems.Add(U.T("3 天後 09:00"), null, (s, e) => board.SetDue(n, DateTime.Today.AddDays(3).AddHours(9)));
            due.DropDownItems.Add(U.T("下週一 09:00"), null, (s, e) =>
            {
                int add = ((int)DayOfWeek.Monday - (int)DateTime.Today.DayOfWeek + 7) % 7; if (add == 0) add = 7;
                board.SetDue(n, DateTime.Today.AddDays(add).AddHours(9));
            });
            due.DropDownItems.Add(U.T("清除到期日"), null, (s, e) => board.SetDue(n, null));
            m.Items.Add(due);

            var color = new ToolStripMenuItem(U.T("顏色"));
            foreach (var h in Theme.Current.Palette)
            {
                string hex = h;
                var bmp = new Bitmap(16, 16);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(U.ParseColor(hex, Color.White));
                    g.DrawRectangle(Pens.Gray, 0, 0, 15, 15);
                }
                color.DropDownItems.Add(new ToolStripMenuItem(hex, bmp, (s, e) => board.SetColor(n, hex)) { Checked = string.Equals(n.Color, hex, StringComparison.OrdinalIgnoreCase) });
            }
            color.DropDownItems.Add(U.T("自訂…"), null, (s, e) => board.SetColor(n, U.PickColor(n.Color)));
            m.Items.Add(color);

            var move = new ToolStripMenuItem(U.T("移到類別"));
            foreach (var c in board.Store.Data.Categories)
            {
                string name = c.Name;
                move.DropDownItems.Add(new ToolStripMenuItem(name, null, (s, e) => board.MoveToCategory(n, name)) { Enabled = name != n.Category });
            }
            m.Items.Add(move);

            if (!string.IsNullOrEmpty(n.Assignee))
                m.Items.Add(U.T("取消指派"), null, (s, e) => board.Unassign(n));
            m.Items.Add(U.T("封存"), null, (s, e) => board.ArchiveNote(n));
            m.Items.Add(U.T("複製一份"), null, (s, e) =>
            {
                if (!n.Done && !board.CanPlace(n.Category, new Note())) return;
                var cp = n.Clone(); cp.Id = Guid.NewGuid().ToString("N"); cp.Created = U.NowStr(); cp.Order = n.Order + 1;
                cp.Checklist = n.Checklist == null ? null : n.Checklist.Select(ci => new CheckItem { Text = ci.Text, Done = ci.Done }).ToList();
                cp.RemindedDue = false; cp.RemindedPre = false; cp.SnoozeUntil = null;
                board.Store.Data.Notes.Add(cp); board.Dirty(true);
            });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(U.T("刪除"), null, (s, e) => board.DeleteNote(n, true));
            return m;
        }
    }

    // ================================================================ 對話框共用
    public static class DialogBase
    {
        public static void Setup(Form f, string title)
        {
            f.Text = title;
            f.Font = U.UiFont;
            f.Icon = U.AppIcon;
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterScreen;
            f.TopMost = true;
            f.ShowInTaskbar = false;
            f.AutoScaleMode = AutoScaleMode.None;
        }
        public static Label Lbl(Control parent, string text, int x, int y)
        {
            var l = new Label { Text = text, Left = x, Top = y, AutoSize = true };
            parent.Controls.Add(l);
            return l;
        }
    }

    // ================================================================ 編輯便籤
    public class NoteDialog : Form
    {
        public bool DeleteRequested;
        public Func<string, bool, bool> CanSave;   // (類別, 是否完成) → 可否儲存
        CheckedListBox clItems;
        TextBox tItem;
        Label lProgress;
        TextBox tTitle, tBody;
        ComboBox cCat, cPri;
        CheckBox chkDue, chkDone;
        DateTimePicker dDue;
        Panel preview;
        string color;
        List<Button> swatches = new List<Button>();

        public NoteDialog(Note n, List<Category> cats, bool isNew)
        {
            DialogBase.Setup(this, isNew ? U.T("新增便籤") : U.T("編輯便籤"));
            KeyPreview = true;
            color = string.IsNullOrEmpty(n.Color) ? Theme.Current.Palette[0] : n.Color;
            int L = U.S(14), X = U.S(78), W = U.S(380), y = U.S(14);
            Func<int, int> S = U.S;

            DialogBase.Lbl(this, U.T("標題"), L, y + S(3));
            tTitle = new TextBox { Left = X, Top = y, Width = W, Text = n.Title ?? "" };
            Controls.Add(tTitle); y += S(32);

            DialogBase.Lbl(this, U.T("內容"), L, y + S(3));
            tBody = new TextBox
            {
                Left = X, Top = y, Width = W, Height = S(130), Multiline = true, AcceptsReturn = true, AcceptsTab = false,
                ScrollBars = ScrollBars.Vertical, Text = (n.Body ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n")
            };
            Controls.Add(tBody); y += S(138);

            // 檢查清單
            DialogBase.Lbl(this, U.T("檢查清單"), L, y + S(3));
            lProgress = new Label { Left = L, Top = y + S(22), AutoSize = true, ForeColor = Color.Gray, Font = U.SmallFont };
            Controls.Add(lProgress);
            int listW = W - S(86);
            clItems = new CheckedListBox { Left = X, Top = y, Width = listW, Height = S(96), CheckOnClick = true, IntegralHeight = false };
            if (n.Checklist != null) foreach (var ci in n.Checklist) clItems.Items.Add(ci.Text, ci.Done);
            clItems.ItemCheck += (s, e) => BeginInvoke(new Action(UpdateProgress));
            clItems.DoubleClick += (s, e) =>
            {
                int i = clItems.SelectedIndex; if (i < 0) return;
                var t = U.InputBox(U.T("編輯項目"), U.T("項目內容："), (string)clItems.Items[i]);
                if (!string.IsNullOrEmpty(t)) { bool c = clItems.GetItemChecked(i); clItems.Items[i] = t; clItems.SetItemChecked(i, c); }
            };
            Controls.Add(clItems);
            int bx2 = X + listW + S(6), bw2 = W - listW - S(6);
            Action<string, int, Action> sideBtn = (text, top, act) =>
            {
                var b = new Button { Text = text, Left = bx2, Top = top, Width = bw2, Height = S(26) };
                b.Click += (s, e) => act();
                Controls.Add(b);
            };
            sideBtn(U.T("上移"), y, () => MoveItem(-1));
            sideBtn(U.T("下移"), y + S(32), () => MoveItem(1));
            sideBtn(U.T("移除"), y + S(64), () =>
            {
                int i = clItems.SelectedIndex; if (i < 0) return;
                clItems.Items.RemoveAt(i);
                if (clItems.Items.Count > 0) clItems.SelectedIndex = Math.Min(i, clItems.Items.Count - 1);
                UpdateProgress();
            });
            y += S(102);
            tItem = new TextBox { Left = X, Top = y, Width = listW };
            Controls.Add(tItem);
            Action addItem = () =>
            {
                var t = tItem.Text.Trim(); if (t.Length == 0) return;
                clItems.Items.Add(t, false); tItem.Clear(); UpdateProgress();
            };
            tItem.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter && !e.Control) { e.SuppressKeyPress = true; addItem(); } };
            sideBtn(U.T("加入"), y - S(1), addItem);
            y += S(36);
            UpdateProgress();

            DialogBase.Lbl(this, U.T("所屬類別"), L, y + S(3));
            cCat = new ComboBox { Left = X, Top = y, Width = S(150), DropDownStyle = ComboBoxStyle.DropDown };
            foreach (var c in cats) cCat.Items.Add(c.Name);
            cCat.Text = n.Category ?? (cats.Count > 0 ? cats[0].Name : "");
            Controls.Add(cCat);
            DialogBase.Lbl(this, U.T("重要性"), X + S(170), y + S(3));
            cPri = new ComboBox { Left = X + S(230), Top = y, Width = W - S(230), DropDownStyle = ComboBoxStyle.DropDownList };
            cPri.Items.AddRange(new object[] { U.T("低"), U.T("一般"), U.T("重要"), U.T("緊急") });
            cPri.SelectedIndex = Math.Max(0, Math.Min(3, n.Priority));
            Controls.Add(cPri); y += S(34);

            DialogBase.Lbl(this, U.T("到期日"), L, y + S(4));
            var due = U.ParseDue(n.Due);
            chkDue = new CheckBox { Left = X, Top = y + S(3), Width = S(20), Checked = due != null };
            dDue = new DateTimePicker
            {
                Left = X + S(22), Top = y, Width = S(140), Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd HH:mm", Value = due ?? DateTime.Today.AddDays(1).AddHours(9), Enabled = due != null
            };
            chkDue.CheckedChanged += (s, e) => dDue.Enabled = chkDue.Checked;
            Controls.Add(chkDue); Controls.Add(dDue);
            int bx = X + S(168);
            AddQuick(U.T("今晚"), bx, y, () => DateTime.Today.AddHours(18)); bx += S(71);
            AddQuick(U.T("明天"), bx, y, () => DateTime.Today.AddDays(1).AddHours(9)); bx += S(71);
            AddQuick(U.T("下週"), bx, y, () => DateTime.Today.AddDays(7).AddHours(9));
            y += S(36);

            DialogBase.Lbl(this, U.T("顏色"), L, y + S(4));
            int sx = X;
            foreach (var h in Theme.Current.Palette)
            {
                string hex = h;
                var b = new Button { Left = sx, Top = y, Width = S(26), Height = S(26), FlatStyle = FlatStyle.Flat, BackColor = U.ParseColor(hex, Color.White), Tag = hex, Cursor = Cursors.Hand };
                b.Click += (s, e) => { color = hex; UpdateColor(); };
                swatches.Add(b); Controls.Add(b);
                sx += S(29);
            }
            var custom = new Button { Text = U.T("自訂…"), Left = sx + S(4), Top = y, Width = W - (sx - X) - S(4), Height = S(26) };
            custom.Click += (s, e) => { var c = U.PickColor(color); if (c != null) { color = c; UpdateColor(); } };
            Controls.Add(custom);
            y += S(34);

            DialogBase.Lbl(this, U.T("預覽"), L, y + S(6));
            preview = new Panel { Left = X, Top = y, Width = W, Height = S(30), BorderStyle = BorderStyle.FixedSingle };
            preview.Paint += (s, e) =>
            {
                var c = U.ParseColor(color, Color.LightYellow);
                TextRenderer.DrawText(e.Graphics, string.IsNullOrEmpty(tTitle.Text) ? U.T("便籤標題") : tTitle.Text, U.TitleFont,
                    new Rectangle(S(8), 0, preview.Width - S(16), preview.Height), U.TextOn(c), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            tTitle.TextChanged += (s, e) => preview.Invalidate();
            Controls.Add(preview); y += S(40);

            chkDone = new CheckBox { Text = U.T("已完成"), Left = X, Top = y, AutoSize = true, Checked = n.Done };
            Controls.Add(chkDone);
            var hint = new Label { Text = U.T("Ctrl+Enter 儲存"), Left = X + S(100), Top = y + S(3), AutoSize = true, ForeColor = Color.Gray, Font = U.SmallFont };
            Controls.Add(hint);
            y += S(36);

            var save = new Button { Text = U.T("儲存"), Left = X + W - S(172), Top = y, Width = S(82), Height = S(30), DialogResult = DialogResult.OK };
            var cancel = new Button { Text = U.T("取消"), Left = X + W - S(82), Top = y, Width = S(82), Height = S(30), DialogResult = DialogResult.Cancel };
            save.Click += (s, e) =>
            {
                if (tTitle.Text.Trim().Length == 0 && tBody.Text.Trim().Length == 0)
                { U.Info(U.T("請輸入標題或內容。")); DialogResult = DialogResult.None; }
                else if (cCat.Text.Trim().Length == 0)
                { U.Info(U.T("請選擇或輸入類別。")); DialogResult = DialogResult.None; }
                else if (CanSave != null && !CanSave(cCat.Text.Trim(), chkDone.Checked))
                { DialogResult = DialogResult.None; }
            };
            Controls.Add(save); Controls.Add(cancel);
            if (!isNew)
            {
                var del = new Button { Text = U.T("刪除"), Left = L, Top = y, Width = S(82), Height = S(30), ForeColor = Color.Firebrick };
                del.Click += (s, e) =>
                {
                    if (U.Ask(U.T("確定刪除這個便籤？"))) { DeleteRequested = true; DialogResult = DialogResult.Cancel; Close(); }
                };
                Controls.Add(del);
            }
            CancelButton = cancel;
            ClientSize = new Size(X + W + L, y + S(44));
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; save.PerformClick(); }
            };
            UpdateColor();
            Shown += (s, e) => { tTitle.Focus(); tTitle.SelectAll(); };
        }

        void MoveItem(int d)
        {
            int i = clItems.SelectedIndex, j = i + d;
            if (i < 0 || j < 0 || j >= clItems.Items.Count) return;
            var t = clItems.Items[i]; bool c = clItems.GetItemChecked(i);
            clItems.Items.RemoveAt(i); clItems.Items.Insert(j, t); clItems.SetItemChecked(j, c);
            clItems.SelectedIndex = j;
        }

        void UpdateProgress()
        {
            int total = clItems.Items.Count, done = clItems.CheckedItems.Count;
            lProgress.Text = total == 0 ? "" : done + "/" + total;
        }

        void AddQuick(string text, int x, int y, Func<DateTime> f)
        {
            var b = new Button { Text = text, Left = x, Top = y - U.S(1), Width = U.S(68), Height = U.S(26) };
            b.Click += (s, e) => { chkDue.Checked = true; dDue.Value = f(); };
            Controls.Add(b);
        }

        void UpdateColor()
        {
            foreach (var b in swatches)
            {
                bool sel = string.Equals((string)b.Tag, color, StringComparison.OrdinalIgnoreCase);
                b.FlatAppearance.BorderSize = sel ? 3 : 1;
                b.FlatAppearance.BorderColor = sel ? Color.FromArgb(30, 80, 160) : Color.Silver;
            }
            preview.BackColor = U.ParseColor(color, Color.LightYellow);
            preview.Invalidate();
        }

        public void ApplyTo(Note n)
        {
            n.Title = tTitle.Text.Trim();
            n.Body = tBody.Text.TrimEnd();
            n.Category = cCat.Text.Trim();
            n.Priority = cPri.SelectedIndex;
            n.Due = chkDue.Checked ? U.FmtDue(dDue.Value) : null;
            n.Color = color;
            n.Done = chkDone.Checked;
            var list = new List<CheckItem>();
            for (int i = 0; i < clItems.Items.Count; i++)
                list.Add(new CheckItem { Text = (string)clItems.Items[i], Done = clItems.GetItemChecked(i) });
            n.Checklist = list.Count > 0 ? list : null;
            n.Updated = U.NowStr();
        }
    }

    // ================================================================ 封存的卡片
    public class ArchiveDialog : Form
    {
        BoardForm board;
        ListView lv;

        public ArchiveDialog(BoardForm b)
        {
            board = b;
            DialogBase.Setup(this, U.T("封存的卡片"));
            FormBorderStyle = FormBorderStyle.Sizable; MinimumSize = new Size(U.S(420), U.S(260));
            Func<int, int> S = U.S;
            lv = new ListView { View = View.Details, FullRowSelect = true, MultiSelect = true, HideSelection = false,
                Left = S(12), Top = S(12), Width = S(536), Height = S(300), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right };
            lv.Columns.Add(U.T("標題"), S(240));
            lv.Columns.Add(U.T("所屬類別"), S(130));
            lv.Columns.Add(U.T("封存時間"), S(140));
            lv.DoubleClick += (s, e) => RestoreSelected();
            Controls.Add(lv);
            int by = S(322);
            var restore = new Button { Text = U.T("還原"), Left = S(12), Top = by, Width = S(90), Height = S(30), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            restore.Click += (s, e) => RestoreSelected();
            var del = new Button { Text = U.T("永久刪除"), Left = S(108), Top = by, Width = S(100), Height = S(30), ForeColor = Color.Firebrick, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            del.Click += (s, e) =>
            {
                var sel = Selected();
                if (sel.Count == 0) return;
                if (!U.Ask(U.T("永久刪除選取的 ") + sel.Count + U.T(" 張卡片？此動作無法復原。"))) return;
                foreach (var n in sel) board.Store.Data.Notes.Remove(n);
                board.Dirty(false); Reload();
            };
            var close = new Button { Text = U.T("關閉"), Left = S(458), Top = by, Width = S(90), Height = S(30), DialogResult = DialogResult.OK, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            Controls.AddRange(new Control[] { restore, del, close });
            CancelButton = close;
            ClientSize = new Size(S(560), S(364));
            Reload();
        }

        List<Note> Selected() { return lv.SelectedItems.Cast<ListViewItem>().Select(i => (Note)i.Tag).ToList(); }

        void RestoreSelected()
        {
            foreach (var n in Selected()) board.Restore(n);
            Reload();
        }

        void Reload()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (var n in board.Store.Data.Notes.Where(x => x.Archived).OrderByDescending(x => x.ArchivedAt ?? ""))
            {
                var it = new ListViewItem(string.IsNullOrEmpty(n.Title) ? U.T("（無標題）") : n.Title) { Tag = n };
                it.SubItems.Add(n.Category ?? "");
                it.SubItems.Add(n.ArchivedAt ?? "");
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            Text = U.T("封存的卡片") + " (" + lv.Items.Count + ")";
        }
    }

    // ================================================================ 類別管理
    public class CategoryDialog : Form
    {
        BoardForm board;
        ListBox list;

        public CategoryDialog(BoardForm b)
        {
            board = b;
            DialogBase.Setup(this, U.T("管理類別"));
            Func<int, int> S = U.S;
            list = new ListBox { Left = S(12), Top = S(12), Width = S(220), Height = S(260), DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = S(28), IntegralHeight = false };
            list.DrawItem += DrawItem;
            list.DoubleClick += (s, e) => Do(c => board.RenameCategory(c));
            Controls.Add(list);
            int x = S(244), y = S(12);
            AddBtn(U.T("新增…"), x, ref y, () => { var name = U.InputBox(U.T("新增類別"), U.T("類別名稱："), ""); if (!string.IsNullOrEmpty(name)) { if (board.FindCat(name) != null) U.Info(U.T("已有同名類別。")); else { board.Store.Data.Categories.Add(new Category { Name = name, Color = Theme.Current.Palette[board.Store.Data.Categories.Count % Theme.Current.Palette.Length] }); board.Dirty(true); } } Reload(name); });
            AddBtn(U.T("重新命名…"), x, ref y, () => Do(c => board.RenameCategory(c)));
            AddBtn(U.T("變更顏色…"), x, ref y, () => Do(c => board.RecolorCategory(c)));
            AddBtn(U.T("上移"), x, ref y, () => Do(c => board.ShiftCategory(c, -1)));
            AddBtn(U.T("下移"), x, ref y, () => Do(c => board.ShiftCategory(c, 1)));
            AddBtn(U.T("刪除…"), x, ref y, () => Do(c => board.DeleteCategory(c)));
            var close = new Button { Text = U.T("關閉"), Left = x, Top = S(244), Width = S(100), Height = S(28), DialogResult = DialogResult.OK };
            Controls.Add(close);
            CancelButton = close; AcceptButton = close;
            ClientSize = new Size(S(356), S(284));
            Reload(null);
        }

        void AddBtn(string t, int x, ref int y, Action a)
        {
            var b = new Button { Text = t, Left = x, Top = y, Width = U.S(100), Height = U.S(28) };
            b.Click += (s, e) => a();
            Controls.Add(b);
            y += U.S(34);
        }

        void Do(Action<Category> a)
        {
            var c = list.SelectedItem as Category;
            if (c == null) { U.Info(U.T("請先選擇一個類別。")); return; }
            a(c);
            Reload(board.Store.Data.Categories.Contains(c) ? c.Name : null);
        }

        void Reload(string select)
        {
            list.Items.Clear();
            foreach (var c in board.Store.Data.Categories) list.Items.Add(c);
            for (int i = 0; i < list.Items.Count; i++)
                if (((Category)list.Items[i]).Name == select) list.SelectedIndex = i;
            if (list.SelectedIndex < 0 && list.Items.Count > 0) list.SelectedIndex = 0;
        }

        void DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var c = (Category)list.Items[e.Index];
            int sz = e.Bounds.Height - U.S(10);
            var sw = new Rectangle(e.Bounds.X + U.S(6), e.Bounds.Y + U.S(5), sz, sz);
            using (var b = new SolidBrush(U.ParseColor(c.Color, Color.Gray))) e.Graphics.FillRectangle(b, sw);
            e.Graphics.DrawRectangle(Pens.Gray, sw);
            int cnt = board.Store.Data.Notes.Count(n => n.Category == c.Name);
            TextRenderer.DrawText(e.Graphics, c.Name + "  (" + cnt + ")", U.UiFont,
                new Rectangle(sw.Right + U.S(8), e.Bounds.Y, e.Bounds.Width - sw.Right - U.S(8), e.Bounds.Height),
                (e.State & DrawItemState.Selected) != 0 ? SystemColors.HighlightText : SystemColors.ControlText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    // ================================================================ 設定
    public class SettingsDialog : Form
    {
        Settings cfg;
        TextBox tDir;
        CheckBox chkAuto, chkDone, chkStart, chkTaskbar;
        NumericUpDown nKeep, nRemind, nColW;
        TrackBar tOpacity;
        Label lOpacity;
        Button bBoard;
        ComboBox cTheme, cLang, cLimitCat, cDoneCat, cProgCat;
        TextBox tMyName;
        CheckBox chkArchive;
        NumericUpDown nLimit;
        Dictionary<string, int> limits = new Dictionary<string, int>();
        List<Category> cats;
        string boardColor;
        public bool AutoStartChoice;

        public SettingsDialog(Settings s, bool autoStart, List<Category> categories)
        {
            cfg = s; boardColor = s.BoardColor; cats = categories;
            foreach (var c in cats) limits[c.Name] = c.Limit;
            DialogBase.Setup(this, U.T("設定"));
            Func<int, int> S = U.S;
            int L = S(14), X = S(150), y = S(14);

            DialogBase.Lbl(this, U.T("主題"), L, y + S(3));
            cTheme = new ComboBox { Left = X, Top = y, Width = S(180), DropDownStyle = ComboBoxStyle.DropDownList };
            DialogBase.Lbl(this, U.T("語言"), X + S(192), y + S(3));
            cLang = new ComboBox { Left = X + S(254), Top = y, Width = S(80), DropDownStyle = ComboBoxStyle.DropDownList };
            cLang.Items.AddRange(new object[] { "English", "繁體中文" });
            cLang.SelectedIndex = s.Language == "zh-TW" ? 1 : 0;
            Controls.Add(cLang);
            foreach (var t in Theme.All) cTheme.Items.Add(U.T(t.Name));
            cTheme.SelectedIndex = Math.Max(0, Array.FindIndex(Theme.All, t => t.Key == s.Theme));
            Controls.Add(cTheme);
            y += S(36);

            var g1 = new GroupBox { Text = U.T("雲端備份（Google 雲端硬碟）"), Left = L, Top = y, Width = S(470), Height = S(168) };
            Controls.Add(g1);
            DialogBase.Lbl(g1, U.T("備份資料夾"), S(12), S(30));
            tDir = new TextBox { Left = S(90), Top = S(26), Width = S(366), Text = s.BackupDir ?? "" };
            g1.Controls.Add(tDir);
            var browse = new Button { Text = U.T("瀏覽…"), Left = S(90), Top = S(56), Width = S(80), Height = S(26) };
            browse.Click += (o, e) =>
            {
                using (var fb = new FolderBrowserDialog { Description = U.T("選擇備份位置（建議選 Google 雲端硬碟裡的資料夾）"), SelectedPath = tDir.Text })
                    if (fb.ShowDialog(this) == DialogResult.OK) tDir.Text = fb.SelectedPath;
            };
            var detect = new Button { Text = U.T("自動偵測 Google 雲端硬碟"), Left = S(176), Top = S(56), Width = S(190), Height = S(26) };
            detect.Click += (o, e) =>
            {
                var gd = U.DetectGoogleDrive();
                if (gd == null) U.Info(U.T("找不到 Google 雲端硬碟資料夾。\n請先安裝並登入「Google 雲端硬碟電腦版 (Google Drive for desktop)」，或手動選擇資料夾。"));
                else tDir.Text = gd;
            };
            g1.Controls.Add(browse); g1.Controls.Add(detect);
            chkAuto = new CheckBox { Text = U.T("自動備份（變更後約 1.5 分鐘內、關閉時）"), Left = S(90), Top = S(90), AutoSize = true, Checked = s.AutoBackup };
            g1.Controls.Add(chkAuto);
            DialogBase.Lbl(g1, U.T("保留每日快照"), S(90), S(124));
            nKeep = new NumericUpDown { Left = S(190), Top = S(120), Width = S(60), Minimum = 1, Maximum = 365, Value = Math.Max(1, Math.Min(365, s.KeepDays)) };
            g1.Controls.Add(nKeep);
            DialogBase.Lbl(g1, U.T("天"), S(256), S(124));
            y += S(180);

            DialogBase.Lbl(this, U.T("到期前提醒"), L, y + S(3));
            nRemind = new NumericUpDown { Left = X, Top = y, Width = S(70), Minimum = 0, Maximum = 10080, Value = Math.Max(0, Math.Min(10080, s.RemindBeforeMin)) };
            Controls.Add(nRemind);
            DialogBase.Lbl(this, U.T("分鐘（0＝只在到期時提醒）"), X + S(76), y + S(3));
            y += S(34);

            DialogBase.Lbl(this, U.T("看板透明度"), L, y + S(6));
            tOpacity = new TrackBar { Left = X - S(6), Top = y, Width = S(220), Minimum = 40, Maximum = 100, TickFrequency = 10, Value = Math.Max(40, Math.Min(100, s.Opacity)) };
            lOpacity = new Label { Left = X + S(220), Top = y + S(6), AutoSize = true, Text = tOpacity.Value + "%" };
            tOpacity.ValueChanged += (o, e) => lOpacity.Text = tOpacity.Value + "%";
            Controls.Add(tOpacity); Controls.Add(lOpacity);
            y += S(46);

            DialogBase.Lbl(this, U.T("欄寬"), L, y + S(3));
            nColW = new NumericUpDown { Left = X, Top = y, Width = S(70), Minimum = 170, Maximum = 500, Increment = 10, Value = Math.Max(170, Math.Min(500, s.ColumnWidth)) };
            Controls.Add(nColW);
            DialogBase.Lbl(this, U.T("看板背景色"), X + S(110), y + S(3));
            bBoard = new Button { Left = X + S(190), Top = y - S(1), Width = S(60), Height = S(26), FlatStyle = FlatStyle.Flat };
            Action showBoard = () =>
            {
                var t = Theme.All[Math.Max(0, cTheme.SelectedIndex)];
                bBoard.BackColor = string.IsNullOrEmpty(boardColor) ? t.Board : U.ParseColor(boardColor, t.Board);
                bBoard.Text = string.IsNullOrEmpty(boardColor) ? U.T("主題") : "";
                bBoard.ForeColor = U.TextOn(bBoard.BackColor);
            };
            bBoard.Click += (o, e) => { var c = U.PickColor(U.Hex(bBoard.BackColor)); if (c != null) { boardColor = c; showBoard(); } };
            var bReset = new Button { Text = U.T("預設"), Left = X + S(256), Top = y - S(1), Width = S(52), Height = S(26) };
            bReset.Click += (o, e) => { boardColor = null; showBoard(); };
            cTheme.SelectedIndexChanged += (o, e) => { boardColor = null; showBoard(); };
            showBoard();
            Controls.Add(bBoard); Controls.Add(bReset);
            y += S(36);

            // 類別規則：數量上限、完成類別
            DialogBase.Lbl(this, U.T("限制數量的類別"), L, y + S(3));
            cLimitCat = new ComboBox { Left = X, Top = y, Width = S(150), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var c in cats) cLimitCat.Items.Add(c.Name);
            DialogBase.Lbl(this, U.T("最多"), X + S(160), y + S(3));
            nLimit = new NumericUpDown { Left = X + S(200), Top = y, Width = S(52), Minimum = 0, Maximum = 99 };
            DialogBase.Lbl(this, U.T("張（0＝不限）"), X + S(258), y + S(3));
            bool syncing = false;
            cLimitCat.SelectedIndexChanged += (o, e) => { syncing = true; int v; limits.TryGetValue((string)cLimitCat.SelectedItem, out v); nLimit.Value = v; syncing = false; };
            nLimit.ValueChanged += (o, e) => { if (!syncing && cLimitCat.SelectedItem != null) limits[(string)cLimitCat.SelectedItem] = (int)nLimit.Value; };
            int pick = cats.FindIndex(c => c.Limit > 0);
            if (pick < 0) pick = cats.FindIndex(c => new[] { "ongoing", "doing", "進行中", "in progress" }.Contains(c.Name.Trim().ToLowerInvariant()));
            if (cats.Count > 0) cLimitCat.SelectedIndex = Math.Max(0, pick);
            Controls.Add(cLimitCat); Controls.Add(nLimit);
            y += S(34);
            DialogBase.Lbl(this, U.T("完成類別"), L, y + S(3));
            cDoneCat = new ComboBox { Left = X, Top = y, Width = S(150), DropDownStyle = ComboBoxStyle.DropDownList };
            cDoneCat.Items.Add(U.T("（無）"));
            foreach (var c in cats) cDoneCat.Items.Add(c.Name);
            cDoneCat.SelectedIndex = Math.Max(0, cats.FindIndex(c => c.Name == s.DoneList) + 1);
            Controls.Add(cDoneCat);
            var hint = new Label { Text = U.T("（拖進來會勾選全部檢查項目）"), Left = X + S(160), Top = y + S(4), AutoSize = true, ForeColor = Color.Gray, Font = U.SmallFont };
            Controls.Add(hint);
            y += S(30);
            chkArchive = new CheckBox { Text = U.T("每週五 15:00 後自動封存完成類別的卡片"), Left = X, Top = y, AutoSize = true, Checked = s.AutoArchive };
            Controls.Add(chkArchive);
            y += S(32);
            DialogBase.Lbl(this, U.T("進行中類別"), L, y + S(3));
            cProgCat = new ComboBox { Left = X, Top = y, Width = S(150), DropDownStyle = ComboBoxStyle.DropDownList };
            cProgCat.Items.Add(U.T("（無）"));
            foreach (var c in cats) cProgCat.Items.Add(c.Name);
            cProgCat.SelectedIndex = Math.Max(0, cats.FindIndex(c => c.Name == s.InProgressList) + 1);
            Controls.Add(cProgCat);
            DialogBase.Lbl(this, U.T("指派給"), X + S(160), y + S(3));
            tMyName = new TextBox { Left = X + S(218), Top = y, Width = S(116), Text = string.IsNullOrWhiteSpace(s.MyName) ? Environment.UserName : s.MyName };
            Controls.Add(tMyName);
            y += S(26);
            var hint2 = new Label { Text = U.T("（卡片進來時自動指派給你，並標上當天日期）"), Left = X, Top = y, AutoSize = true, ForeColor = Color.Gray, Font = U.SmallFont };
            Controls.Add(hint2);
            y += S(28);

            chkDone = new CheckBox { Text = U.T("顯示已完成的便籤"), Left = X, Top = y, AutoSize = true, Checked = s.ShowDone };
            Controls.Add(chkDone); y += S(28);
            chkTaskbar = new CheckBox { Text = U.T("在工作列顯示圖示（按關閉鈕會最小化到工作列）"), Left = X, Top = y, AutoSize = true, Checked = s.TaskbarIcon };
            Controls.Add(chkTaskbar); y += S(28);
            chkStart = new CheckBox { Text = U.T("開機自動啟動"), Left = X, Top = y, AutoSize = true, Checked = autoStart };
            Controls.Add(chkStart); y += S(40);

            var ok = new Button { Text = U.T("確定"), Left = S(318), Top = y, Width = S(80), Height = S(30), DialogResult = DialogResult.OK };
            var cancel = new Button { Text = U.T("取消"), Left = S(404), Top = y, Width = S(80), Height = S(30), DialogResult = DialogResult.Cancel };
            ok.Click += (o, e) =>
            {
                string dir = tDir.Text.Trim();
                if (dir.Length > 0 && !Directory.Exists(dir)) { U.Info(U.T("備份資料夾不存在：\n") + dir); DialogResult = DialogResult.None; return; }
                cfg.BackupDir = dir.Length > 0 ? dir : null;
                cfg.AutoBackup = chkAuto.Checked;
                cfg.KeepDays = (int)nKeep.Value;
                cfg.RemindBeforeMin = (int)nRemind.Value;
                cfg.Opacity = tOpacity.Value;
                cfg.ColumnWidth = (int)nColW.Value;
                cfg.BoardColor = boardColor;
                cfg.Theme = Theme.All[Math.Max(0, cTheme.SelectedIndex)].Key;
                cfg.ShowDone = chkDone.Checked;
                cfg.AskedBackup = true;
                AutoStartChoice = chkStart.Checked;
                cfg.TaskbarIcon = chkTaskbar.Checked;
                cfg.Language = cLang.SelectedIndex == 1 ? "zh-TW" : "en";
                foreach (var c in cats) { int v; if (limits.TryGetValue(c.Name, out v)) c.Limit = v; }
                cfg.DoneList = cDoneCat.SelectedIndex <= 0 ? null : (string)cDoneCat.SelectedItem;
                cfg.InProgressList = cProgCat.SelectedIndex <= 0 ? null : (string)cProgCat.SelectedItem;
                cfg.MyName = tMyName.Text.Trim() == Environment.UserName ? null : tMyName.Text.Trim();
                cfg.AutoArchive = chkArchive.Checked;
            };
            Controls.Add(ok); Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
            var ver = new Label { Text = "Mello v" + AppInfo.Version, Left = L, Top = y + S(8), AutoSize = true, ForeColor = Color.Silver, Font = U.SmallFont };
            new ToolTip().SetToolTip(ver, "Mello v" + AppInfo.Version + U.T("\n資料位置：") + AppDomain.CurrentDomain.BaseDirectory);
            Controls.Add(ver);
            ClientSize = new Size(S(498), y + S(44));
        }
    }

    // ================================================================ 提醒視窗
    public class ReminderForm : Form
    {
        public static List<ReminderForm> Open = new List<ReminderForm>();
        BoardForm board;
        Note note;
        string headline;

        public ReminderForm(BoardForm b, Note n, string head)
        {
            board = b; note = n; headline = head;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Font = U.UiFont;
            Size = new Size(U.S(340), U.S(132));
            BackColor = U.ParseColor(n.Color, Color.LightYellow);
            DoubleBuffered = true;
            Func<int, int> S = U.S;

            var fg = U.TextOn(BackColor);
            var close = new Label { Text = "×", Left = Width - S(28), Top = S(4), Width = S(24), Height = S(22), TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, ForeColor = fg };
            close.Click += (s, e) => Close();
            Controls.Add(close);

            int bw = S(74), by = Height - S(38), bx = S(12);
            AddBtn(U.T("開啟"), bx, by, bw, () => { Close(); board.OpenFromReminder(note); }); bx += bw + S(6);
            AddBtn(U.T("10 分後"), bx, by, bw, () => { board.Snooze(note, 10); Close(); }); bx += bw + S(6);
            AddBtn(U.T("1 小時後"), bx, by, bw, () => { board.Snooze(note, 60); Close(); }); bx += bw + S(6);
            AddBtn(U.T("完成"), bx, by, Width - bx - S(12), () => { if (!note.Done) board.ToggleDone(note); Close(); });

            Open.Add(this);
            Restack();
        }

        void AddBtn(string t, int x, int y, int w, Action a)
        {
            var b = new Button { Text = t, Left = x, Top = y, Width = w, Height = U.S(28), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(250, 250, 250), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = Color.Silver;
            b.Click += (s, e) => a();
            Controls.Add(b);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00000008 /*TOPMOST*/ | 0x00000080 /*TOOLWINDOW*/ | 0x08000000 /*NOACTIVATE*/;
                return cp;
            }
        }

        static void Restack()
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int y = wa.Bottom - U.S(12);
            foreach (var f in Open)
            {
                y -= f.Height;
                f.Location = new Point(wa.Right - f.Width - U.S(12), y);
                y -= U.S(8);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Open.Remove(this);
            Restack();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var fg = U.TextOn(BackColor);
            using (var p = new Pen(U.Blend(BackColor, Color.Black, 0.35), 1)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (var b = new SolidBrush(U.PriorityColor(note.Priority))) g.FillRectangle(b, 0, 0, U.S(5), Height);
            var dueAt = U.ParseDue(note.Due); bool overdue = dueAt != null && dueAt.Value <= DateTime.Now;
            var hc = overdue ? (fg == Color.White ? Color.FromArgb(255, 205, 210) : Color.FromArgb(198, 40, 40)) : (fg == Color.White ? Color.FromArgb(255, 224, 178) : Color.FromArgb(230, 81, 0));
            TextRenderer.DrawText(g, headline, U.SmallBold, new Rectangle(U.S(14), U.S(8), Width - U.S(48), U.S(18)), hc, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, string.IsNullOrEmpty(note.Title) ? (note.Body ?? "") : note.Title, U.TitleFont,
                new Rectangle(U.S(14), U.S(28), Width - U.S(28), U.S(42)), fg, TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            var d = U.ParseDue(note.Due);
            if (d != null)
                TextRenderer.DrawText(g, U.T("到期：") + d.Value.ToString("yyyy/M/d (ddd) HH:mm", U.Cul) + U.T("　類別：") + note.Category, U.SmallFont,
                    new Rectangle(U.S(14), U.S(70), Width - U.S(28), U.S(18)), U.Blend(fg, BackColor, 0.25), TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }
}
