# ING_plugins — ING legacy（WPF）插件集

这是一组面向 **ING legacy / 第一代 WPF 版（1.17）** 的独立插件源码与发行包。插件只加载到 ING 的插件体系中，不修改 ING 安装目录里的程序文件；各插件运行时的行为见下文对应章节。

- 作者：yoyokirby
- 目标版本：ING 1.17 legacy（Windows / .NET Framework 4.8 / WPF）
- ING：https://github.com/amatukaze/ing

## 0. 简介
本段为人工编写。
当前提供以下自用插件，请按个人需求选择。

QuestEnhance：加载任务列表时自动刷掉在其他客户端已提交的任务，与其他(如手机端)并用时重刷任务无需重启浏览器。并提供按id屏蔽任务功能(默认关闭)

SortieReconLog：在战斗剧透画面提示6-3的航空侦查资源结果，以备F5。
<img width="485" height="400" alt="Snipaste_2026-12-22_17-52-44" src="https://github.com/user-attachments/assets/46e6fcf8-1080-478c-bbbb-52157e99d62d" />

TabLayout：允许在不影响主界面的情况下修改战斗剧透画面的横竖排版，并记忆当前布局，重启后自动恢复布局。

EquipmentIconFix：提供新版本装备图标，用户亦可在文件中自行替换或删除对应svg。并支持区分爆雷/投射机、水侦/水爆
<img width="216" height="114" alt="Snipaste_2026-12-22_19-00-24" src="https://github.com/user-attachments/assets/efc77bc0-6092-4f1b-8f17-74c6d3cedb04" />
<img width="161" height="167" alt="Snipaste_2026-12-22_19-00-13" src="https://github.com/user-attachments/assets/64d57b09-2a3c-4d0b-bf0f-86bb9f32a487" />
<img width="1013" height="113" alt="Snipaste_2026-12-22_18-59-58" src="https://github.com/user-attachments/assets/c271c108-da02-4d8c-8b39-92578679b07c" />

GameViewFix：修正2026-12更新后游戏画面有滚动条的问题。

## 1. 包目录

本次上传包含以下文件（都放在同一目录）：

| 文件 | 内容 |
|---|---|
| `ING_plugins-source-2026-12-22.zip` | 源码包：五个插件的源码、构建脚本、测试，以及必要的构建/发行资源；根目录为 `ING_plugins/`，正文即本说明。 |
| `GameViewFix-1.0.0.zip` | 已编译发行包，内含 `GameViewFix/HeavenlyWind.Plugin.GameViewFix.dll`。 |
| `EquipmentIconFix-1.2.0.zip` | 已编译发行包，内含插件 DLL、`icons/`、`variants/` 和说明。 |
| `SortieReconLog-1.1.1.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `TabLayout-1.1.0.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `QuestEnhance-1.2.1.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `README.md` | 本说明文档（源码包中也有一份）。 |
| `SHA256SUMS.txt` | 以上 zip 与本说明文件的 SHA-256 校验值。 |

## 2. 插件与版本

| 目录 / release 包 | 版本 | 程序集 | 功能 | 设置界面 |
|---|---:|---|---|---|
| `GameViewFix` | 1.0.0 | `HeavenlyWind.Plugin.GameViewFix.dll` | 2026-12 的 DMM/KanColle 页面结构更新后，ING 的游戏画面提取会出现滚动条或露出游戏之外的网页；本插件在 Fiddler 代理层给游戏页面注入适配的 CSS/JS，使提取画面固定为游戏区域。 | 无 |
| `EquipmentIconFix` | 1.2.0 | `HeavenlyWind.Plugin.EquipmentIconFix.dll` | 修复 ING 自己界面中因装备图标类型缺失而显示 `?` 的问题：使用内嵌的官方基础图标包，并合并插件目录中的 `icons/*.svg`、`variants/*.svg` 及可选的 `equipment_icon_extra.json`，写回 ING `DataStore` 的 `equipment_icon` 项。 | Tools → `装备图标对比`（只读） |
| `SortieReconLog` | 1.1.1 | `HeavenlyWind.Plugin.SortieReconLog.dll` | 监听本次出击中的航空侦查事件，把航空侦查结果和资源图标/数量追加到出击面板海图标题后面，直到回港或开始新出击。需要开启“显示战斗信息（剧透）”（默认开启）。 | 无 |
| `TabLayout` | 1.1.0 | `HeavenlyWind.Plugin.TabLayout.dll` | 让出击 Tab 内的 Battle / Battle.Information 使用 ING 原生横版或竖版布局（A/B），并记住出击 Tab 在主窗口右侧的停靠状态与分栏宽度，重启后自动恢复。 | Tools → `TabLayout` |
| `QuestEnhance` | 1.2.1 | `HeavenlyWind.Plugin.QuestEnhance.dll` | 收到 `api_tab_id=0` 的完整任务列表时覆盖 ING 当前任务表；支持屏蔽指定任务数字 ID（`api_no`），使游戏原生任务界面和 ING 任务面板都不显示；并保留“重置任务状态”按钮作为兜底。 | Tools → `设置屏蔽任务列表` |

所有发行包都是独立插件，可单独安装，也可同时安装。

## 3. 安装发行包

1. 完全退出 ING。
2. 解压对应 release zip，把 zip 内的插件文件夹放进 ING 的 `Plugins` 目录。例如：

   ```text
   <ING>\Plugins\QuestEnhance\HeavenlyWind.Plugin.QuestEnhance.dll
   ```

3. 启动 ING，在插件列表中确认版本与插件名；需要设置页的插件可在 Tools 页打开对应页面。

## 4. 源码结构

源码包根目录 `ING_plugins/` 的内容：

```text
ING_plugins/
    README.md
    GameViewFix/
    EquipmentIconFix/
    SortieReconLog/
    TabLayout/
    QuestEnhance/
```

每个插件目录内保留：

- C# 源码和 `AssemblyInfo.cs`；
- `build.ps1` / `build.cmd`；
- `tests/` 下的测试源码和 `run-tests.ps1`（部分还有 `run-tests.cmd`）。

`EquipmentIconFix/` 还包含：

- `equipment_icon_base.json`：编译时嵌入 DLL 的官方基础图标包（52 个图标）；
- `icons/`、`variants/`：当前发行版使用的最终 SVG 资源。构建本身只生成 DLL；制作完整发行包时需把这两个目录与 DLL 一起放入插件目录。

源码包**不包含**以下非必要内容：

- ING 的源码、参考程序集、反编译或二进制文件（不能作为本插件代码的一部分再分发）；
- `_tmp` 下的临时测试工程和探针程序；
- 已编译的 `dist`/发行包（它们作为上面的独立 release zip 提供）；
- 开发过程中的原始 SVG 备份、对齐前版本、预览 PNG、历史截图、个人修改记录和逐插件开发日志；
- 各插件的长版开发说明文档；安装与使用以本说明和 release zip 内的说明为准。

## 5. 构建与测试

### 5.1 工具链

需要：

- Windows；
- .NET Framework 4.8（使用系统自带的旧版 `csc.exe`，源码保持 C# 5 兼容语法）；
- ING 1.17 legacy 的程序集作为编译/测试引用。

构建脚本和测试脚本都接受 `-IngDir` 参数。最简单的方式是直接指向已安装的 ING 1.17 目录：

```powershell
$ing = "C:\path\to\ING-1.17.0"
powershell -NoProfile -ExecutionPolicy Bypass -File .\QuestEnhance\build.ps1 -IngDir $ing
powershell -NoProfile -ExecutionPolicy Bypass -File .\QuestEnhance\tests\run-tests.ps1 -IngDir $ing
```

不传 `-IngDir` 时，脚本默认查找 `.\_reference\ing-1.17-refs`（该目录不包含在源码包内）。也可以自行在仓库根目录准备这个目录，放入脚本声明的程序集。

各插件构建时直接引用的 ING 程序集：

| 插件 | 直接引用 |
|---|---|
| `GameViewFix` | `FiddlerCore4.dll`、`HeavenlyWind.Extensibility.dll` |
| `EquipmentIconFix` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`Newtonsoft.Json.dll` |
| `SortieReconLog` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Newtonsoft.Json.dll`、`Sakuno.Base.dll` |
| `TabLayout` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`Sakuno.Base.dll`、`Sakuno.UserInterface.dll` |
| `QuestEnhance` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Sakuno.SystemInterop.dll`、`Newtonsoft.Json.dll`、`FiddlerCore4.dll` |

测试运行器还会从同一个 `-IngDir` 复制它们运行所需的 ING/Sakuno/Fiddler 程序集；因此直接把 `-IngDir` 指向完整 ING 安装目录最省事。

构建输出默认写到仓库根目录的 `dist\<插件名>\`，测试运行时生成 `_tmp\<插件名>-tests\`。

### 5.2 打包时的验证

本次源码包在打包前/后用 ING 1.17 安装目录作为 `-IngDir` 重新构建并运行了各插件的默认测试：

| 插件 | 结果 |
|---|---|
| `GameViewFix` | 22 项通过 |
| `EquipmentIconFix` | 62 项常规测试通过（另有 `tests/DataStoreIntegrationTest.cs` 开发集成测试，需 ING 运行时副本，默认不随主测试运行） |
| `SortieReconLog` | 5 项通过 |
| `TabLayout` | 6 项通过 |
| `QuestEnhance` | 9 项通过 |

`EquipmentIconFix` 的 `DataStoreIntegrationTest.cs` 需要一份 ING v1.17 运行时副本（至少 `HeavenlyWind.Base`、`System.Data.SQLite`、`x64/SQLite.Interop` 和 `Local/`），用于验证真实 DataStore 合并；它不会访问生产 ING 目录，也不在默认的 `tests\run-tests.ps1` 中自动运行。

## 6. 各插件使用要点

### 6.1 GameViewFix

- 不需要设置页。
- 通过 ING 已加载的 FiddlerCore 事件，在游戏页面 HTML 送到浏览器前注入适配规则（DMM 游戏页、DMM iframe、kcs2 游戏页）。
- 安装并重启 ING 后进入游戏，等待 ING 自动提取游戏画面；预期只看到固定尺寸的游戏画面，没有滚动条，不会露出游戏画面之外的网页内容。
- 若插件列表里有 GameViewFix 但效果没有变化，先确认页面被 DMM 新结构替换时 ING 打开了 1.17 legacy 版、插件 DLL 位于 `Plugins\GameViewFix\`，并查看 ING 日志中 `[GameViewFix]` 相关行。

### 6.2 EquipmentIconFix

- 插件启动时读取 DLL 内嵌的官方基础图标包，并扫描插件数据目录下的 `icons\*.svg` 与 `variants\*.svg`；可选读取 `equipment_icon_extra.json`。
- 合并优先级：`icons/*.svg` > `equipment_icon_extra.json` > 内嵌基础包；`variants` 用于按装备 DataContext 切换特殊图标（icon 10 水爆、icon 17 爆雷）。
- 结果写回 ING `Local\DataStore.db` 的 `equipment_icon` 项，并保留原 timestamp；插件会监听 ING 更新服务覆盖该数据，重新合并。
- 注意：写回 `equipment_icon` 是持久行为；卸载 DLL 后已合并的数据仍会留在 DataStore 中，直到后续 ING 更新服务覆盖。安装/卸载前建议备份 `Local\DataStore.db`。
- Tools → `装备图标对比` 是只读对比页；可切换原版/新版/并排和尺寸，不会修改数据。
- SVG 图标文件名开头的数字即图标 id；支持的 SVG 子集、渐变跳过和 `<use>`/文本等限制见源码注释与 `SvgIconConverter.cs`。

### 6.3 SortieReconLog

- 无设置页。需要“显示战斗信息（剧透）”开启（默认开启）。
- 插件把本次出击中的航空侦查事件结果追加到 6-3 海图标题后面，直到回港或开始新出击时清除。
- 依赖 ING 已解析的航空侦查事件；不会向游戏服务器额外请求数据。
- 详细效果和已知限制见发行包 README。

### 6.4 TabLayout

- Tools → `TabLayout`：
  - `出击 Tab 使用`：`A. 横版布局` / `B. 竖版布局`，默认 B；只改出击 Tab 内 Battle / Battle.Information 的原生模板。
  - `启动时恢复出击 Tab 停靠`：第一次把出击 Tab 手动拖到主窗口右侧分栏并调整宽度后自动记录，之后启动自动恢复；把出击 Tab 拖回下方 GameInformation 标签栏会清除记录。
- 停靠恢复只支持主窗口内右侧分栏，不处理撕出的独立 `TabWindow`；宽度按像素（DIP）保存。
- 旧 `SortieTabLayout` 设置 key 会自动迁移；需删除旧的 `Plugins\SortieTabLayout` 目录。

### 6.5 QuestEnhance

- Tools → `设置屏蔽任务列表` 页面：
  - **屏蔽任务功能总开关**；
  - 任务数字 ID（`api_no`）输入、添加、已屏蔽列表与移除；
  - 原来的 **重置任务状态** 按钮。
- 总开关与 ID 列表保存在 `DataStore`：
  - `questenhance.block.enabled`
  - `questenhance.block.ids`
- 启用总开关且列表非空时，插件在 Fiddler `BeforeResponse` 阶段处理所有 `api_get_member/questlist` 响应：
  - 移除 `api_list` / `api_c_list` 顶层匹配的 `api_no`；
  - 保留内部奖励选择项（`api_select_rewards[].api_no`）；
  - 不修改 `api_count` / `api_exec_count` 等计数字段；
  - 改写后的响应保持 ASCII（非 ASCII 文本以 `\uXXXX` 转义），避免 charset/乱码问题。
- 游戏原生任务界面和 ING 任务面板都会隐藏被屏蔽任务；ING 侧还会过滤 `QuestsViewModel` 的任务快照，移除被屏蔽任务和 ING 因计数补齐的 `Quest.Dummy` 占位。
- 修改设置后 ING 任务面板立即刷新；浏览器里已经打开的游戏原生任务界面需要重新打开任务界面（重新请求 questlist）才会应用新设置。
- `api_tab_id=0` 的完整任务列表仍会自动覆盖当前任务表；这是独立于屏蔽开关的行为。
- 屏蔽仅过滤客户端收到的数据，服务器端的任务状态不变。被屏蔽任务在游戏原生界面中的分页/计数表现需按实际 ING 版本观察；如出现异常可关闭总开关恢复。
- 详细的代理过滤、显示过滤和测试说明见发行包 README。

## 7. 运行影响与安全提示

- 这些插件运行在 ING 进程内，使用 ING 的插件机制、WPF 视觉树、DataStore 或已加载的 FiddlerCore 事件。
- `GameViewFix` 通过 Fiddler 改写游戏页面 HTML；`QuestEnhance` 通过 Fiddler 改写 questlist API 响应；`EquipmentIconFix` 写 ING `Local\DataStore.db` 的 `equipment_icon` 项；其它插件操作 ING 内存中的视图/数据模型。
- 本仓库不包含 ING、FiddlerCore 或其它第三方软件的源代码或二进制文件；构建 ING 插件所需的 ING 程序集由使用者从自己的 ING 1.17 安装获取。请遵守相应软件的许可/使用条款。
- 这些插件针对 ING 1.17 legacy 的内部结构编写；ING 更新后内部类型、XAML、API 或 Fiddler 处理方式可能变化，插件可能需要调整。

## 8. 说明

- 除 `GameViewFix` 外，发行包内的 `README.txt`（`EquipmentIconFix` 还包含图标目录说明）提供该插件更详细的使用与限制说明；本 README 是整套源码/发行包的统一说明。`GameViewFix` 发行包只包含 DLL，安装与使用说明以本文件为准。
- 完整性校验见同目录 `SHA256SUMS.txt`。
