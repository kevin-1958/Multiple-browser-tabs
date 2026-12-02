using System;
using System.Collections.Generic;
using System.Globalization;

namespace MultiBrowser
{
    /// <summary>中英文切换：以中文原文为 key，英文为目标语言</summary>
    public static class Lang
    {
        public const string Chinese = "zh";
        public const string English = "en";

        private static string current = Chinese;

        public static string Current
        {
            get { return current; }
            set { current = (value == English) ? English : Chinese; }
        }

        public static bool IsEnglish { get { return current == English; } }

        public static string T(string zh)
        {
            if (string.IsNullOrEmpty(zh) || current != English) return zh;
            string en;
            if (Map.TryGetValue(zh, out en)) return en;
            return zh;
        }

        /// <summary>切换语言后需要重建界面</summary>
        public static void Toggle()
        {
            Current = IsEnglish ? Chinese : English;
        }

        private static readonly Dictionary<string, string> Map = Build();

        private static Dictionary<string, string> Build()
        {
            Dictionary<string, string> m = new Dictionary<string, string>(StringComparer.Ordinal);
            Add(m, "多开浏览器配置管理器", "Multi-Browser Profile Manager");
            Add(m, "多开浏览器配置管理器 安装程序", "Multi-Browser Profile Manager Setup");
            Add(m, "为每个账号创建独立的浏览器环境（--user-data-dir）", "Separate browser environment per account (--user-data-dir)");
            Add(m, "个分类", "categories");
            Add(m, "个配置", "profiles");

            // ---- 主界面 ----
            Add(m, "{0} 个分类 · {1} 个配置 · {2}环境目录 {3}", "{0} categories · {1} profiles · {2}data root {3}");
            Add(m, "管理员模式 · ", "Admin mode · ");
            Add(m, "＋ 新建分类", "＋ New category");
            Add(m, "新建分类", "New category");
            Add(m, "分类 ▾", "Categories ▾");
            Add(m, "展开分类列表，可跳转、调整顺序", "Open category list: jump or reorder");
            Add(m, "新建配置", "New profile");
            Add(m, "点击添加", "Click to add");
            Add(m, "还没有选择配置", "No profile selected");
            Add(m, "点击上方「新建配置」创建独立的浏览器环境，双击头像即可启动",
                  "Click \"New profile\" above to create a separate browser environment, then double-click the avatar to launch");
            Add(m, "① 选择浏览器", "① Pick browser");
            Add(m, "② 新建分类", "② New category");
            Add(m, "③ 新建配置", "③ New profile");
            Add(m, "④ 双击头像启动", "④ Double-click to launch");
            Add(m, "数据目录", "Data folder");
            Add(m, "启动命令", "Command");
            Add(m, "编号 ", "No. ");
            Add(m, "双击头像可直接启动 · 右键查看更多操作", "Double-click the avatar to launch · right-click for more");
            Add(m, "打开目录", "Open folder");
            Add(m, "复制命令", "Copy cmd");
            Add(m, "启动浏览器", "Launch browser");
            Add(m, "卸载", "Remove");
            Add(m, "删除选中配置及其浏览器数据目录", "Delete the selected profile and its browser data");
            Add(m, "导入", "Import");
            Add(m, "导出", "Export");
            Add(m, "选择浏览器", "Choose browser");
            Add(m, "选择用于多开的浏览器", "Choose the browser used for multi-open");
            Add(m, "未选择", "Not selected");
            Add(m, "默认：", "Default: ");
            Add(m, "点击选择用于多开的浏览器", "Click to choose the browser");
            Add(m, "更多设置", "More settings");

            // ---- 配置卡片 / 分类 ----
            Add(m, "启动参数…", "Launch args…");
            Add(m, "关闭该配置的浏览器", "Close this profile's browser");
            Add(m, "重命名", "Rename");
            Add(m, "重命名配置", "Rename profile");
            Add(m, "打开数据目录", "Open data folder");
            Add(m, "复制启动命令", "Copy launch command");
            Add(m, "删除配置", "Delete profile");
            Add(m, "上移", "Move up");
            Add(m, "下移", "Move down");
            Add(m, "重命名分类", "Rename category");
            Add(m, "删除分类", "Delete category");
            Add(m, "当前分类上移", "Move current category up");
            Add(m, "当前分类下移", "Move current category down");
            Add(m, "重命名当前分类", "Rename current category");
            Add(m, "删除当前分类", "Delete current category");

            // ---- 设置菜单 ----
            Add(m, "数据目录设置…", "Data folder settings…");
            Add(m, "打开数据根目录", "Open data root");
            Add(m, "重新检测浏览器", "Detect browsers again");
            Add(m, "关于", "About");
            Add(m, "设置", "Settings");
            Add(m, "设置已保存", "Settings saved");
            Add(m, "数据根目录已更新", "Data root updated");
            Add(m, "语言 / Language", "Language / 语言");
            Add(m, " - 多开浏览器配置管理器", " - Multi-Browser Profile Manager");
            Add(m, "设置 - 多开浏览器配置管理器", "Settings - Multi-Browser Profile Manager");
            Add(m, "选择浏览器 - 多开浏览器配置管理器", "Choose browser - Multi-Browser Profile Manager");
            Add(m, "启动参数 - 多开浏览器配置管理器", "Launch args - Multi-Browser Profile Manager");
            Add(m, "示例：--lang=zh-CN  --window-size=1280,800  --disable-features=Translate\r\n参数原样拼在命令行末尾；值里有空格就用英文双引号包起来。",
                  "Examples: --lang=zh-CN  --window-size=1280,800  --disable-features=Translate\r\nAppended verbatim; quote values that contain spaces.");

            // ---- 名称弹窗 ----
            Add(m, "创建", "Create");
            Add(m, "保存", "Save");
            Add(m, "添加", "Add");
            Add(m, "取消", "Cancel");
            Add(m, "确定", "OK");
            Add(m, "提示", "Notice");
            Add(m, "名称不能为空", "Name cannot be empty");
            Add(m, "分类最多 99 个，编号自动分配为 {0}；其下配置编号将以 {0} 开头。",
                  "At most 99 categories. This one gets No. {0}; its profiles will start with {0}.");
            Add(m, "分类编号 {0} 保持不变。", "Category number {0} stays unchanged.");
            Add(m, "编号自动分配为 {0}\n数据目录：{1}", "Number is assigned automatically: {0}\nData folder: {1}");
            Add(m, "编号 {0} 与数据目录保持不变。", "Number {0} and the data folder stay unchanged.");

            // ---- 浏览器弹窗 ----
            Add(m, "每个配置会以独立 --user-data-dir 启动，账号互不影响。",
                  "Each profile launches with its own --user-data-dir, so accounts never interfere.");
            Add(m, "浏览其他程序…", "Browse other app…");
            Add(m, "没有自动检测到浏览器，请点击下方「浏览其他程序…」手动选择。",
                  "No browser detected. Use \"Browse other app…\" below to pick one manually.");
            Add(m, "请选择一个浏览器。", "Please pick a browser.");
            Add(m, "选择浏览器程序", "Choose browser executable");
            Add(m, "可执行文件|*.exe|所有文件|*.*", "Executables|*.exe|All files|*.*");

            // ---- 设置弹窗 ----
            Add(m, "① 浏览器数据根目录（--user-data-dir 的父目录）", "① Browser data root (parent of --user-data-dir)");
            Add(m, "每新建一个配置，会在该目录下按编号创建独立文件夹（如 01001）。修改后只影响之后新建的配置。",
                  "Each new profile gets a numbered folder here (e.g. 01001). Only affects profiles created later.");
            Add(m, "浏览…", "Browse…");
            Add(m, "② 程序数据文件（配置清单 data.json）", "② App data file (profile list: data.json)");
            Add(m, "状态：可写 ✓", "Status: writable ✓");
            Add(m, "状态：不可写 ✗（请在下面换目录，或用管理员身份运行）",
                  "Status: NOT writable ✗ (pick another folder below, or run as administrator)");
            Add(m, "③ 启动前的进程处理", "③ Process handling before launch");
            Add(m, "该配置的浏览器还在运行时，先关闭它再启动（只关这个配置自己的进程）",
                  "Close this profile's browser before launch (only its own processes)");
            Add(m, "启动前关闭所有浏览器进程（含你日常使用的，慎用：会关掉正在浏览的网页）",
                  "Close ALL browsers before launch (also your daily one)");
            Add(m, "默认只关「本配置」的浏览器：按命令行里的 --user-data-dir 和上次启动的 PID 精确匹配，不会误杀日常浏览器。",
                  "Only this profile's browser is closed: matched by --user-data-dir plus the PID recorded at launch.");
            Add(m, "该目录当前无法写入：\n", "This folder is not writable:\n");
            Add(m, "目录不可写", "Folder not writable");
            Add(m, "目录不能为空。", "Folder cannot be empty.");
            Add(m, "选择浏览器数据根目录", "Choose browser data root");
            Add(m, "选择配置数据根目录", "Choose profile data root");

            // ---- 启动参数弹窗 ----
            Add(m, "启动参数 · ", "Launch args · ");
            Add(m, "下面这条是程序自动添加的基础参数，不要重复填：",
                  "These base arguments are added automatically — do not repeat them:");
            Add(m, "附加参数（只保存在这个配置里，每次启动都会带上）：",
                  "Extra arguments (saved for this profile only, passed on every launch):");
            Add(m, "示例：--lang=zh-CN  --window-size=1280,800  --disable-features=Translate\r\n参数原样拼在命令行末尾；值里有空格就用英文双引号包起来。",
                  "Examples: --lang=zh-CN  --window-size=1280,800  --disable-features=Translate\r\nArguments are appended verbatim; quote values containing spaces.");

            // ---- 提示 / 询问 ----
            Add(m, "请先选择一个配置", "Select a profile first");
            Add(m, "请先创建一个分类", "Create a category first");
            Add(m, "已创建「{0}」（编号 {1}）", "Created \"{0}\" (No. {1})");
            Add(m, "已添加「{0}」（编号 {1}）", "Added \"{0}\" (No. {1})");
            Add(m, "已卸载「{0}」", "Removed \"{0}\"");
            Add(m, "已导出到 {0}", "Exported to {0}");
            Add(m, "已选择 {0}", "Selected {0}");
            Add(m, "配置已删除（含数据目录）", "Profile deleted (including its data folder)");
            Add(m, "配置已删除", "Profile deleted");
            Add(m, "配置已重命名", "Profile renamed");
            Add(m, "分类已重命名", "Category renamed");
            Add(m, "分类已删除", "Category deleted");
            Add(m, "已保存启动参数", "Launch arguments saved");
            Add(m, "已清空附加参数", "Extra arguments cleared");
            Add(m, "启动命令已复制到剪贴板", "Launch command copied to clipboard");
            Add(m, "已启动「{0}」 · 编号 {1}", "Launched \"{0}\" · No. {1}");
            Add(m, "启动失败：", "Launch failed: ");
            Add(m, "打开目录失败：", "Failed to open folder: ");
            Add(m, "复制失败：", "Copy failed: ");
            Add(m, "导出失败：", "Export failed: ");
            Add(m, "文件解析失败：", "Cannot parse file: ");
            Add(m, "文件内容不是有效的配置", "File is not a valid profile file");
            Add(m, "「{0}」已上移", "\"{0}\" moved up");
            Add(m, "「{0}」已下移", "\"{0}\" moved down");
            Add(m, "分类已达上限（99 个），请先删除不需要的分类", "Category limit reached (99). Delete some first.");
            Add(m, "当前分类的配置已达上限（999 个）", "This category already has 999 profiles.");
            Add(m, "删除分类「{0}」及其 {1} 个配置。\n\n是：同时删除这 {1} 个配置的浏览器数据目录\n否：只从列表中删除，保留数据目录\n取消：返回",
                  "Delete category \"{0}\" and its {1} profile(s).\n\nYes: also delete their browser data folders\nNo: remove from list only, keep the data\nCancel: go back");
            Add(m, "卸载「{0}」（编号 {1}）？\n\n将同时删除它的浏览器数据目录：\n{2}\n\n此操作不可恢复。",
                  "Remove \"{0}\" (No. {1})?\n\nIts browser data folder will be deleted too:\n{2}\n\nThis cannot be undone.");
            Add(m, "该配置正在运行", "This profile is running");
            Add(m, "配置「{0}」（编号 {1}）的浏览器还在运行，共 {2} 个进程。\n\n要关闭它再重新启动吗？\n只关闭这个配置的进程，不影响你日常使用的浏览器。",
                  "The browser for \"{0}\" (No. {1}) is still running ({2} processes).\n\nClose it and launch again?\nOnly this profile's processes are closed.");
            Add(m, "启动前关闭浏览器", "Close browsers before launch");
            Add(m, "检测到 {0} 个浏览器进程正在运行（包括你平时自己用的）。\n\n启动前全部关闭吗？未保存的网页会丢失。",
                  "Found {0} running browser processes (including your daily browser).\n\nClose them all before launch? Unsaved pages will be lost.");
            Add(m, "已关闭 {0} 个浏览器进程", "Closed {0} browser processes");
            Add(m, "已关闭该配置的 {0} 个浏览器进程", "Closed {0} process(es) of this profile");
            Add(m, "已关闭 {0} 个进程", "Closed {0} process(es)");
            Add(m, "关闭配置「{0}」的 {1} 个浏览器进程？\n未保存的网页会丢失。",
                  "Close {1} browser process(es) of \"{0}\"?\nUnsaved pages will be lost.");
            Add(m, "关闭该配置的浏览器", "Close this profile's browser");
            Add(m, "该配置的浏览器没有在运行", "This profile's browser is not running");
            Add(m, "文件名冲突", "File name conflict");
            Add(m, "多开浏览器配置_", "MultiBrowser-profiles_");
            Add(m, "导出配置", "Export profiles");
            Add(m, "导入配置", "Import profiles");
            Add(m, "配置文件 (*.json)|*.json", "Profile file (*.json)|*.json");
            Add(m, "配置文件 (*.json)|*.json|所有文件 (*.*)|*.*", "Profile file (*.json)|*.json|All files (*.*)|*.*");
            Add(m, "导入完成：新增 {0} 个分类、{1} 个配置", "Import done: {0} categories, {1} profiles added");
            Add(m, "，{0} 个因数量上限被跳过", ", {0} skipped (limit reached)");
            Add(m, "多开浏览器配置管理器 {0}\n\n每个配置使用独立的 --user-data-dir 启动浏览器，\n实现同一台电脑上多个账号同时在线。\n\n编号规则：分类 01-99 + 配置 001-999\n例如第 1 个分类下第 1 个配置 = 01001\n\n数据文件：{1}",
                  "Multi-Browser Profile Manager {0}\n\nEach profile launches the browser with its own --user-data-dir,\nso multiple accounts can stay signed in on one PC.\n\nNumbering: category 01-99 + profile 001-999\ne.g. first profile of the first category = 01001\n\nData file: {1}");
            Add(m, "多开浏览器配置管理器 1.0", "Multi-Browser Profile Manager 1.0");
            Add(m, "分类-", "Category-");
            Add(m, "配置", "Profile");
            Add(m, "浏览器", "Browser");

            // ---- 卸载 / 帮助 ----
            Add(m, "卸载程序", "Uninstall");
            Add(m, "卸载本程序（可先备份配置和浏览器数据）", "Uninstall this app (optionally back up first)");
            Add(m, "卸载 - 多开浏览器配置管理器", "Uninstall - Multi-Browser Profile Manager");
            Add(m, "卸载本程序", "Uninstall this app");
            Add(m, "将删除程序文件、桌面与开始菜单快捷方式。\n配置清单和浏览器数据建议先备份，备份后仍保留在本机，可随时恢复。",
                  "Program files, desktop and Start-menu shortcuts will be removed.\nBack up your profile list and browser data first if you may need them later.");
            Add(m, "卸载前先备份配置和浏览器数据到：", "Back up profiles and browser data before uninstalling to:");
            Add(m, "选择备份目录", "Choose backup folder");
            Add(m, "备份中包含浏览器数据目录（体积可能很大，几十 MB 到几 GB）",
                  "Include browser data folders in the backup (can be large, tens of MB to a few GB)");
            Add(m, "卸载时删除本机的配置和浏览器数据（不勾选则保留）",
                  "Also delete local profiles and browser data (kept if unchecked)");
            Add(m, "注意：程序正在运行，卸载会在窗口关闭后删除自身文件。数据默认保留，方便以后恢复。",
                  "Note: the app is running; its own files are deleted after the window closes. Your data is kept by default.");
            Add(m, "备份目录：", "Backup folder: ");
            Add(m, "请选择备份目录。", "Please choose a backup folder.");
            Add(m, "正在卸载…", "Uninstalling…");
            Add(m, "正在备份配置…", "Backing up profiles…");
            Add(m, "正在复制 ", "Copying ");
            Add(m, "正在清理快捷方式和卸载信息…", "Cleaning shortcuts and uninstall info…");
            Add(m, "正在删除本机数据…", "Deleting local data…");
            Add(m, "正在删除程序文件…", "Removing program files…");
            Add(m, "卸载时出错：", "Uninstall failed: ");
            Add(m, "已备份到 {0}，程序将退出并删除自身。", "Backed up to {0}. The app will exit and delete itself.");
            Add(m, "程序将退出并删除自身文件。", "The app will exit and delete its own files.");
            Add(m, "帮助：这个程序怎么用", "Help: how to use this app");
            Add(m, "帮助 - 多开浏览器配置管理器", "Help - Multi-Browser Profile Manager");
            Add(m, "怎么用这个程序", "How to use this app");
            Add(m, "关闭", "Close");
            Add(m, "删除配置（可含数据）", "Delete profile (with data)");
            Add(m, "删除配置", "Delete profile");            // ---- 程序级 ----
            Add(m, "程序启动失败：", "Startup failed: ");
            Add(m, "发生错误：", "Error: ");
            Add(m, "未处理异常: ", "Unhandled exception: ");
            Add(m, "↔ 滚轮可横向滚动", "↔ scroll with mouse wheel");
            Add(m, "保存配置失败：", "Failed to save settings: ");
            Add(m, "数据目录已切换到：", "Data folder switched to: ");
            Add(m, "数据目录无法写入，改动可能保存失败：", "Data folder is read-only; changes may not be saved: ");
            Add(m, "找不到可写的数据目录：", "No writable data folder found: ");
            return m;
        }

        private static void Add(Dictionary<string, string> m, string zh, string en)
        {
            if (!m.ContainsKey(zh)) m.Add(zh, en);
        }
    }
}
