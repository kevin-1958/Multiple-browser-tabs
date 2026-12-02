# 多开浏览器配置管理器 · Multi-Browser Profile Manager

一个免安装的 Windows 小工具，用来管理「同一台电脑上同时登录多个账号」的浏览器环境。

原理和手动改快捷方式目标属性完全一样：每个配置对应一个独立的 `--user-data-dir` 目录，
点一下就带着这个参数启动浏览器，各账号的 Cookie、缓存、登录状态互不干扰。

```
"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --user-data-dir="C:\Profiles\01001"
```

| 项目 | 说明 |
| --- | --- |
| 当前版本 | **1.3.2** |
| 运行平台 | Windows 10 1809+ / Windows 11（x64 / ARM64，AnyCPU） |
| 界面语言 | **中文 / English 可切换** |
| 数字签名 | 已签名（自签名证书，见「数字签名」） |
| 依赖 | 无第三方运行时，单个 exe |

---

## 一、环境要求

| 需要 | 说明 |
| --- | --- |
| 操作系统 | Windows 10（1809 及以上）/ Windows 11。**不支持** macOS / Linux |
| .NET Framework | **4.8**（Win10 1903+ / Win11 系统自带；更老的系统需自行安装） |
| 浏览器 | Microsoft Edge / Google Chrome / Mozilla Firefox / Brave 任一，程序会自动检测 |
| 权限 | 主程序需要**管理员权限**（每次启动弹一次 UAC），用于写数据目录；安装包本身**不需要**管理员 |
| 磁盘 | 程序本体 < 1 MB；每个配置的浏览器数据几十 MB 到几百 MB，建议放在非系统盘 |
| 开发环境 | 仅从源码重编译时需要 Windows 自带的 `.NET Framework 4.x` 编译器（`csc.exe`），**不需要** Visual Studio / .NET SDK / Node.js |

> 说明：程序是 WinForms + .NET Framework 4.8 编译的，不需要装任何 npm 包、Python 库或浏览器驱动。

---

## 二、从 GitHub 拿到项目后怎么跑

```bash
git clone git@github.com:kevin-1958/Multiple-browser-tabs.git
cd Multiple-browser-tabs
```

三种方式，任选其一：

### 方式 A：用安装包（推荐给普通用户）

1. 双击根目录的 **`多开浏览器配置管理器-安装程序.exe`**
2. 选择安装位置（默认 `%LocalAppData%\Programs\多开浏览器配置管理器`，当前用户目录，不需要管理员）
3. 勾选需要的项：桌面快捷方式 / 开始菜单 / 安装后启动 / 导入签名证书 → 点「安装」
4. 安装完成后桌面会有快捷方式；以后从开始菜单或桌面启动（启动时弹 UAC 点「是」）

卸载：程序里左下角的「卸载程序」，或 Windows「设置 → 应用 → 多开浏览器配置管理器」，或运行安装目录里的 `uninstall.exe`。
卸载默认**保留**你的配置和浏览器数据，勾选删除才会一起清掉。

### 方式 B：绿色版（推荐给不想安装的人）

1. 找到 **`dist\多开浏览器配置管理器.exe`**
2. 复制到任意目录（不要在压缩包里直接双击），双击运行，UAC 点「是」
3. 想放 U 盘/移动硬盘也可以，但要在同一台机器上用（浏览器数据跟着配置目录走）

### 方式 C：从源码重新编译

只需要系统自带的编译器，无需安装任何 SDK：

```bat
build.cmd
```

- 脚本会调用 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
- 产物：`dist\多开浏览器配置管理器.exe`（自动签名，前提是 `证书\MultiBrowser.pfx` 存在）
- 重新打包安装程序：

```bat
csc /target:winexe /out:"多开浏览器配置管理器-安装程序.exe" ^
    /win32icon:src\app.ico /win32manifest:tools\setup.manifest ^
    /resource:dist\多开浏览器配置管理器.exe,Payload.exe ^
    /resource:证书\MultiBrowser.cer,Cert.cer ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    tools\Setup.cs tools\SetupInfo.cs
```

> 仓库里**没有** `证书\MultiBrowser.pfx`（私钥），所以 `build.ps1` 会跳过签名并给出警告。
> 想用自己的证书签：`powershell -File tools\sign.ps1 -Exe dist\多开浏览器配置管理器.exe -Pfx 你的.pfx -Password 你的密码`

---

## 三、部署到其他电脑 / 批量部署

| 场景 | 做法 |
| --- | --- |
| 单机绿色 | 复制 `dist\多开浏览器配置管理器.exe` 过去，双击即用 |
| 多机静默安装 | `多开浏览器配置管理器-安装程序.exe /S /D=D:\Apps\MultiBrowser` |
| 静默卸载 | `uninstall.exe --uninstall /S`（加 `/REMOVEDATA` 连数据一起删） |
| 让 Windows 信任签名 | 把 `证书\MultiBrowser.cer` + `证书\install-cert.cmd` 一起发过去，右键以管理员运行 |
| 迁移已有配置 | 复制 `%AppData%\MultiBrowser\data.json` 和「环境目录」下所有 `01xxx` 文件夹到新机器同路径 |
| 便携数据目录 | 设置环境变量 `MULTIBROWSER_DATA=D:\多开数据` 后再启动 |

---

## 四、中英文切换

- 位置：右上角 **⚙ → 菜单第一项**（`English` / `中文 (Chinese)`）
- 切换后**整个界面立即重建**为对应语言，无需重启；选择保存在 `data.json` 的 `Language` 字段，下次启动保持
- 覆盖范围：主窗口、所有弹窗、右键菜单、提示语、错误信息（英文界面下分类/配置名称等**用户数据**保持原样，不会翻译）
- 安装程序目前只有中文；程序本体是中英双语

![English UI](shots/en-selected.png)

---

## 五、界面

```
┌──────────────────────────────────────────────────────────────┐
│  多开浏览器配置管理器                                           │
│  n 个分类 · m 个配置 · 管理员模式 · 环境目录 …                   │
│                                                              │
│  [＋ 新建分类]  [分类-01] [分类-02] …            [分类 ▾] [⚙]  │
│                                                              │
│  [＋新建配置]  (张)  (李)  (王)   ← 头像卡片，双击直接启动        │
│               01001 01002 01003                              │
│                                                              │
│  ┌── 选中配置详情卡 ──────────────────────────────────────┐    │
│  │  头像  李四号  [编号 01002]                            │    │
│  │  数据目录  C:\…\Profiles\01002                        │    │
│  │  启动命令  "msedge.exe" --user-data-dir="…"           │    │
│  │                        [打开目录] [复制命令] [启动浏览器] │    │
│  └──────────────────────────────────────────────────────┘    │
│  ──────────────────────────────────────────────────────────  │
│  卸载程序          (选择浏览器 / 默认：Microsoft Edge)  导入 导出 ? │
└──────────────────────────────────────────────────────────────┘
```

![主界面](shots/selected.png)

---

## 六、使用流程

1. 点底部中间的「选择浏览器」，选 Edge / Chrome / Firefox（自动检测，也可手动指定 exe）。
2. 点「＋ 新建分类」建分类，填名字，确定即自动保存。
3. 点「＋ 新建配置」建配置，填名字即自动保存，编号自动分配。
4. 单击头像卡片 → 下方详情卡显示编号、数据目录、启动命令。
5. 双击头像卡片（或回车、或点「启动浏览器」）→ 用该配置的独立目录启动浏览器。
6. 右键头像：启动 / 关闭该配置的浏览器 / 重命名 / 启动参数… / 打开数据目录 / 复制启动命令 / 删除。
7. 右键分类标签：上移 / 下移 / 重命名 / 删除。
8. 「分类 ▾」下拉：列出全部分类（带编号和勾选），可快速跳转、当前分类上移/下移、重命名、删除。
9. 右上角 ⚙：语言切换、数据目录设置、打开数据根目录、重新检测浏览器、关于。
10. 右下角「?」：打开帮助窗口，按「界面说明 / 三步上手 / 编号规则 / 右键功能 / 快捷键 / 数据与备份 / FAQ」分节排版。
11. 左下角「卸载程序」：卸载本程序，可先备份配置和浏览器数据（详见第十节）。

---

## 七、编号与目录规则

| 项目 | 规则 | 示例 |
| --- | --- | --- |
| 分类 | 最多 99 个，编号 01–99 | 分类-01 → `01` |
| 单个分类下的配置 | 最多 999 个 | 第 1 个 → `001` |
| 配置总编号 | 分类号 × 1000 + 分类内序号，五位 | `01001`、`01002`、`02001` |
| 数据目录 | `<数据根目录>\<编号>` | `…\Profiles\01001` |

- 删除某个配置后，该序号会被下一个新配置复用；分类号同理，取最小的空闲号。
- 分类排序（上移/下移）**只改显示顺序**，编号与已有数据目录不变，避免把账号指向错目录。
- 每个配置的数据目录在首次启动浏览器时自动创建。

---

## 八、启动前的进程处理

| 模式 | 行为 | 默认 |
| --- | --- | --- |
| 只关本配置 | 该配置自己的浏览器还在运行 → 弹窗确认后只关它 | ✅ 开 |
| 关闭所有浏览器 | 检测到任意浏览器进程就弹窗，确认后全部 `taskkill /F /T` | ❌ 关 |

判定「是不是本配置的进程」有两条证据，都不按进程名一刀切：

1. WMI 读命令行，里面带本配置的 `--user-data-dir="…\01001"`（Firefox 是 `-profile "…"`）；
2. 上次启动时记下的 PID + 进程启动时间（防止 PID 复用误杀）。

两个都匹配不上就不动它。所以你在同一个 Edge 里开着网页、同时用另一个配置开小号，互不影响。

---

## 九、每个配置的启动参数

右键配置 →「启动参数…」，可以给单个配置追加固定参数（存在 data.json 里，跟 01001 绑定），
每次启动、复制命令都会原样带上。基础参数（`--user-data-dir` 之类）程序自己加，不用重复填。

---

## 十、卸载与备份

左下角的「**卸载程序**」用于卸载**本程序**（不是删配置）：

- 弹窗里默认勾选「**卸载前先备份配置和浏览器数据**」，备份目录默认
  `文档\MultiBrowser-Backup-yyyyMMdd-HHmm`，可点「浏览…」改
- 再勾「备份中包含浏览器数据目录」→ 连每个配置的 profile 一起备份（体积可能很大）
- 「卸载时删除本机的配置和浏览器数据」默认**不勾**，数据会留在原处，随时可恢复
- 卸载会清理：程序文件、桌面/开始菜单快捷方式、Windows「应用和功能」里的卸载项；
  程序正在运行无法自删，会由后台命令在退出后删除自身

**删除单个配置**不在这个按钮上，而是在**配置的右键菜单**里：
右键头像 →「删除配置」→ 可选「只删列表」或「连数据一起删」。
分类的删除同理，右键分类标签 →「删除分类」。
## 十一、关于「虚拟硬件配置 / 指纹伪装」

**技术上先说清楚：启动参数改不了硬件指纹。**

- CPU 核心数、内存、GPU 型号、Canvas/WebGL 指纹、字体列表、`navigator.hardwareConcurrency`，
  这些来自浏览器内核和操作系统，没有任何一个 `chrome.exe --xxx` 开关能改。
  商业指纹浏览器（Multilogin / AdsPower 那类）是自己 fork Chromium 改内核，不是传参能实现的。
- `--disable-blink-features=AutomationControlled` 对咱们没用：本程序不是 WebDriver/Playwright 启动的，
  页面里 `navigator.webdriver` 本来就是 `false`，这条参数等于没加。
- 真要做伪装只有两条路：换内核（fork Chromium，几个月工作量），或者开 `--remote-debugging-port`
  用 CDP 注入 JS 覆盖 `navigator`/`canvas`。后者本身就是可检测特征（调试端口、注入时序），
  主流风控早就能识别，属于「看着有用」。
- 同一个配置本来就是同一份 profile —— Cookie、localStorage、设置、窗口大小都固定，时区语言跟随系统。

**不打算把「随机指纹 / 反检测注入」做进这个工具**：那是专门对抗平台风控的，技术上不靠谱，
而且多数平台的服务条款禁止多账号。参数框留给你按需添加，风险自负。

---

## 十二、数字签名

exe 已用自签名代码签名证书签名：

| 项目 | 值 |
| --- | --- |
| 主题 | `CN=LQ Browser Tools, O=LQ, C=CN` |
| 类型 | 自签名（Code Signing EKU），SHA-256 + 时间戳 |
| 私钥 | `证书\MultiBrowser.pfx`，密码 `lq@2026`（**未提交到仓库**） |
| 公钥 | `证书\MultiBrowser.cer` |

- 换电脑后双击 `证书\install-cert.cmd`（建议右键→以管理员身份运行），签名就会显示为「有效」，
  UAC 弹窗里也会显示发布者名称。
- 自签名只能解决「未知发布者 / 文件被篡改」这一层，**不能**消除 SmartScreen 的「Windows 已保护你的电脑」
  ——那是云端信誉机制，只有正规 CA 证书才能彻底消除。

---

## 十三、数据存放位置

| 内容 | 路径 |
| --- | --- |
| 配置文件 | `%AppData%\MultiBrowser\data.json`（不可写时自动回退到 exe 同级 `MultiBrowserData\` 或 `%ProgramData%`） |
| 出错日志 | `%AppData%\MultiBrowser\app.log`、`%Temp%\MultiBrowser-error.log` |
| 浏览器数据 | 默认 `%LocalAppData%\MultiBrowser\Profiles\<编号>` |
| 证书 / 私钥 | 仓库的 `证书\` 目录 |

---

## 十四、常见问题（FAQ）

**Q：提示“保存配置失败：对路径 … 的访问被拒绝”？**
A：1.0.1 起主程序已改为管理员权限启动，正常不会再出现；若仍出现，检查数据目录 ACL，或 ⚙→「数据目录设置」换一个可写目录（对话框会直接显示“可写 / 不可写”）。

**Q：启动时提示“该配置正在运行”？**
A：这个配置的浏览器还开着，选「是」会先关掉它（只关这个配置的进程）再启动；不想关就取消，直接切到那个已打开的窗口即可。

**Q：为什么启动要弹 UAC？**
A：程序要写 `%AppData%` 下的配置和浏览器数据目录。不想弹，可以把 `src\app.manifest` 里的
`requireAdministrator` 改成 `highestAvailable` 或 `asInvoker` 后重新 `build.cmd`（数据目录回退逻辑仍在）。

**Q：可以同时开多少个？**
A：分类 99 × 配置 999 = 99900 个上限，实际受内存和磁盘限制（每个浏览器实例几百 MB）。

**Q：浏览器更新后数据还在吗？**
A：在。数据跟配置目录绑定，与浏览器版本无关。

**Q：怎么彻底删干净？**
A：左下角「卸载程序」→ 勾选「卸载时删除本机的配置和浏览器数据」，程序文件、快捷方式、注册表项、浏览器数据会一起清掉。

**Q：杀毒报毒？**
A：自签名 exe 容易出现启发式误报。可把程序目录加入白名单，或自己用 `build.cmd` 重新编译。

---

## 十五、目录结构

```
多开浏览器配置管理器-安装程序.exe   安装包（源码 tools\Setup.cs）
build.cmd / build.ps1              一键编译 + 自动签名
dist\多开浏览器配置管理器.exe        绿色版主程序
src\                               程序源码（WinForms / .NET Framework 4.8）
  Lang.cs                          中英文词典
  MainForm.cs                      主窗口
  Controls.cs                      自绘控件
  Dialogs.cs                       弹窗
  Store.cs / Models.cs             数据与编号规则
  ProcTools.cs / ProcessLaunch.cs  进程处理与降权启动
  Theme.cs / Program.cs / app.manifest / app.ico
tools\                             开发辅助：测试、截图、图标生成、签名、安装器源码
证书\                              公钥证书 + 安装证书脚本
shots\                             界面截图
```

### 测试

```bat
:: 核心逻辑（30 项）
csc /target:exe /main:MultiBrowser.TestCore /out:TestCore.exe src\*.cs tools\TestCore.cs
:: 界面回归（24 项）
csc /target:exe /main:MultiBrowser.GuiTest /out:GuiTest.exe src\*.cs tools\GuiTest.cs
:: 安装 / 卸载（12 项）
csc /target:exe /main:MultiBrowserSetup.SetupTest /out:SetupTest.exe tools\Setup.cs tools\SetupInfo.cs tools\SetupTest.cs
```

---

## 十六、English quick start

1. **Environment**: Windows 10 1809+ / 11, .NET Framework 4.8 (preinstalled), any Chromium/Firefox browser.
2. **Run**: double-click `dist\多开浏览器配置管理器.exe` (accept the UAC prompt — it needs admin to write its data folder),
   or run the installer at the repo root.
3. **Switch language**: ⚙ (top-right) → `中文 (Chinese)` / `English`.
4. **Build from source**: `build.cmd` (uses the built-in `csc.exe`; no SDK required).

Each profile launches the browser with its own `--user-data-dir`, keeping accounts isolated.

---

## 十七、更新记录

| 版本 | 内容 |
| --- | --- |
| 1.3.2 | 修复设置窗口「打开目录」按钮左侧被状态文字（不透明 Label）盖住、看起来缺边的问题；界面回归测试新增「Label 不得盖住按钮」检查 |
| 1.3.1 | 修复按钮描边被窗口边界裁掉导致右边/下边看起来缺角：边框改为“外圈填充描边色 + 内圈填充底色”，并统一把描边路径内缩 1px |
| 1.3.0 | 右键菜单与分类下拉全部改为自绘样式（白底圆角、悬浮高亮、勾选标记）；帮助窗口改为卡片排版（蓝色小标题 + 列表）；修复按钮圆角缺角 |
| 1.2.0 | 「卸载」改为卸载本程序（带备份勾选 + 自删除）；配置删除归入右键菜单；右下角新增「?」帮助；文档补充卸载与备份说明 |
| 1.1.0 | 中英文界面切换（⚙ → English）；新图标；文档补充环境要求与部署说明 |
| 1.0.4 | 启动前进程处理（默认只关本配置，可选关闭全部）；每个配置可保存自定义启动参数；设置里新增启动选项 |
| 1.0.3 | 默认窗口高度减少 100px；分类行滚动提示；「分类 ▾」下拉菜单；分类顺序调整 |
| 1.0.2 | 修复右键头像/分类报「无法访问已释放的对象」；右键菜单改为鼠标位置弹出；旧控件延迟释放 |
| 1.0.1 | 管理员权限启动；数据目录自动回退；浏览器降权启动；代码签名 |
| 1.0.0 | 首个版本：分类/配置管理、编号规则、多浏览器启动、导入导出、卸载 |
