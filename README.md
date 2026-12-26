# ING_plugins — ING 插件集

这是一组面向 **ING legacy / 第一代 WPF 版（1.17）** 的独立插件源码与发行包。插件只加载到 ING 的插件体系中，不修改 ING 安装目录里的程序文件；各插件运行时的行为见下文对应章节。

- 目标版本：ING 1.17 legacy（Windows / .NET Framework 4.8 / WPF）
- ING：https://github.com/amatukaze/ing

## 0. 简介
本段为人工编写。
当前提供以下自用插件，请按个人需求选择。
GameViewFix：修正2026-12更新后游戏画面有滚动条的问题。

EquipmentIconFix：提供新版本装备图标，用户亦可在文件中自行替换或删除对应svg。并支持区分爆雷/投射机、水侦/水爆<br>
<img width="216" height="114" alt="Snipaste_2026-12-22_19-00-24" src="https://github.com/user-attachments/assets/efc77bc0-6092-4f1b-8f17-74c6d3cedb04" /><br>
<img width="161" height="167" alt="Snipaste_2026-12-22_19-00-13" src="https://github.com/user-attachments/assets/64d57b09-2a3c-4d0b-bf0f-86bb9f32a487" /><br>
<img width="1013" height="113" alt="Snipaste_2026-12-22_18-59-58" src="https://github.com/user-attachments/assets/c271c108-da02-4d8c-8b39-92578679b07c" /><br>

SortieReconLog：在战斗剧透画面提示6-3的航空侦查资源结果，以备F5。<br>
<img width="485" height="400" alt="Snipaste_2026-12-22_17-52-44" src="https://github.com/user-attachments/assets/46e6fcf8-1080-478c-bbbb-52157e99d62d" />

TabLayout：允许在不影响主界面的情况下修改战斗剧透画面的横竖排版，并记忆当前布局和挂靠插件窗口，重启后自动恢复布局。

QuestEnhance：加载任务列表时自动刷掉在其他客户端已提交的任务，与其他(如手机端)并用时重刷任务无需重启浏览器。并提供按id屏蔽任务功能(默认关闭)。支持出击海域关键字替换和出击阵容检查(默认关闭)。<br>
<img width="195" height="143" alt="image" src="https://github.com/user-attachments/assets/c483e28c-21d6-4832-8d72-1a4bd38ae9d2" /><br>
<img width="725" height="163" alt="image" src="https://github.com/user-attachments/assets/424d398f-017a-458d-bacd-fe323df36971" />

RoutePrediction：出击路线预测。<br>
<img width="513" height="678" alt="image" src="https://github.com/user-attachments/assets/42096bed-ccc2-4afc-9d3d-4b0c8ef1bcc0" />

ExpeditionCheck：远征成功率检查。<br>
<img width="518" height="775" alt="image" src="https://github.com/user-attachments/assets/e73fb893-2266-4657-a0dc-b9bc1222c5e5" />

SlotItemCheck：自定义装备数量检查，用于检查周期型拆装备任务要求。<br>
<img width="520" height="668" alt="image" src="https://github.com/user-attachments/assets/05a6d2f9-4fe2-484e-983d-7375a635d368" />

NosakiAlarm：基于明石倒计时接口，支持野埼的15/30分钟倒计时。<br>
<img width="198" height="83" alt="image" src="https://github.com/user-attachments/assets/99929213-8aec-4a9b-9b46-8999b72f0691" />

UseItemCheck：查看当前拥有的道具数量。<br>
<img width="481" height="870" alt="image" src="https://github.com/user-attachments/assets/2ef1aaf9-b147-4f91-867f-9766191ba79f" />

ShipAndFleetAdvancedStatus：支持显示舰船开幕反潜、喷进弹幕、对空CI、射程。支持计算舰队触接率、夜侦率、对空CI率、烟幕率、两种TP运输值(在总属性值中)。各项数据可分别开关显示。<br>
<img width="593" height="210" alt="image" src="https://github.com/user-attachments/assets/4990af58-4843-46e8-9040-3e7e362f87c5" />

## 1. 目录


| 文件 | 内容 |
|---|---|
| `GameViewFix-1.0.0.zip` | 已编译发行包，内含 `GameViewFix/HeavenlyWind.Plugin.GameViewFix.dll`。 |
| `EquipmentIconFix-1.2.0.zip` | 已编译发行包，内含插件 DLL、`icons/`、`variants/` 和说明。 |
| `SortieReconLog-1.1.1.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `TabLayout-1.2.0.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `QuestEnhance-1.4.3.zip` | 已编译发行包，内含插件 DLL、说明和数据文件。 |
| `RoutePrediction-1.0.2.zip` | 已编译发行包，内含插件 DLL、说明和许可证/声明。 |
| `ExpeditionCheck-1.0.4.zip` | 已编译发行包，内含插件 DLL、说明和许可证/声明。 |
| `SlotItemCheck-1.0.3.zip` | 已编译发行包，内含插件 DLL 和说明。 |
| `NosakiAlarm-1.0.2.zip` | 已编译发行包，内含插件 DLL、说明和许可证/声明。 |
| `UseItemCheck-1.1.1.zip` | 已编译发行包，内含插件 DLL、说明、`item_positions.json` 和 `icons/` 图标目录。 |
| `ShipAndFleetAdvancedStatus-1.3.1.zip` | 已编译发行包，内含 `Ship&FleetAdvancedStatus/` 目录、DLL 和说明。 |

## 2. 插件与版本

| 目录 / release 包 | 版本 | 程序集 | 功能 | 设置界面 |
|---|---:|---|---|---|
| `GameViewFix` | 1.0.0 | `HeavenlyWind.Plugin.GameViewFix.dll` | 2026-12 的 DMM/KanColle 页面结构更新后，ING 的游戏画面提取会出现滚动条或露出游戏之外的网页；本插件在 Fiddler 代理层给游戏页面注入适配的 CSS/JS，使提取画面固定为游戏区域。 | 无 |
| `EquipmentIconFix` | 1.2.0 | `HeavenlyWind.Plugin.EquipmentIconFix.dll` | 修复 ING 界面中因装备图标类型缺失而显示 `?` 的问题：使用内嵌基础图标包，并合并插件目录中的 `icons/*.svg`、`variants/*.svg` 及可选的 `equipment_icon_extra.json`，写回 ING `DataStore` 的 `equipment_icon` 项。支持水侦/水爆、爆雷/投射机的特殊图标。 | Tools → `装备图标对比`（只读） |
| `SortieReconLog` | 1.1.1 | `HeavenlyWind.Plugin.SortieReconLog.dll` | 监听本次出击中的航空侦查事件，把航空侦查结果和资源图标/数量追加到出击面板海图标题后面，直到回港或开始新出击。 | 无 |
| `TabLayout` | 1.2.0 | `HeavenlyWind.Plugin.TabLayout.dll` | 让出击 Tab 内的 Battle / Battle.Information 使用 ING 原生横版或竖版布局（A/B）；记住出击 Tab 在主窗口右侧的停靠状态与分栏宽度，并记住右侧分栏中的工具页，重启后自动恢复。 | Tools → `布局记忆` |
| `QuestEnhance` | 1.4.3 | `HeavenlyWind.Plugin.QuestEnhance.dll` | 完整任务列表同步；按 ID 屏蔽任务（代理层和 ING 面板同时隐藏）；第一舰队任务编成检查；BasicString 任务描述替换；从 Kanxy 目录更新 `QuestRequirements.json`；已屏蔽任务标题显示。两个显示功能开关默认关闭，可在设置页开启。 | Tools → `任务插件设置` |
| `RoutePrediction` | 1.0.2 | `HeavenlyWind.Plugin.RoutePrediction.dll` | 参考 KantaiHomo 的通常海域（1-1~7-5，37 图）出击路线预测：读取第一舰队/装备/LoS，显示带路规则、概率、手动分歧、敌舰编成和路线图。 | Tools → `航线预测` |
| `ExpeditionCheck` | 1.0.4 | `HeavenlyWind.Plugin.ExpeditionCheck.dll` | 按远征要求逐项检查第 2/3/4 舰队的等级、编成、罐桶、火力/对空/对潜/索敌、士气、补给，并计算大成功概率。 | Tools → `远征检查` |
| `SlotItemCheck` | 1.0.3 | `HeavenlyWind.Plugin.SlotItemCheck.dll` | 用户可自定义多个装备检查清单（标题、若干装备 ID 组合与目标数量）；支持只读/编辑模式、装备图标和名称、未上锁/未装备/在船数量状态、新建/删除/上下移动。 | Tools → `装备数量检查` |
| `NosakiAlarm` | 1.0.2 | `HeavenlyWind.Plugin.NosakiAlarm.dll` | 野埼给粮计时：在舰队总览（远征栏）对应的野埼旗舰舰队行显示 ING 装备图标类型 34 和倒计时。 | 无 |
| `UseItemCheck` | 1.1.1 | `HeavenlyWind.Plugin.UseItemCheck.dll` | 道具一览：按游戏柜格位置显示图标和持有数量（通常 4×8、扩张 4×5）；底部为期间限定模块（13 项）；顶部 Pick up 可按 `☆` 置顶；位置表 `item_positions.json` 可直接修改；数量使用 `api_material` / `api_basic.api_medals` / `Port.Equipment` 覆盖。 | Tools → `道具一览` |
| `Ship&FleetAdvancedStatus` | 1.3.1 | `HeavenlyWind.Plugin.Ship&FleetAdvancedStatus.dll` | 舰队详情追加先制对潜/对空CI/对空喷进弹幕图标、射程模块、顶部触接/夜侦/舰队对空CI/烟幕下拉模块、总属性值下拉中的 TP/TP(战车)；Tools → 更多参数 的 10 个显示开关默认全开。 | Tools → `更多参数` |

所有发行包都是独立插件，可单独安装，也可同时安装。

## 3. 安装发行包

1. 完全退出 ING。
2. 解压对应 release zip，把 zip 内的插件文件夹放进 ING 的 `Plugins` 目录。例如：

   ```text
   <ING>\Plugins\QuestEnhance\HeavenlyWind.Plugin.QuestEnhance.dll
   ```

3. 启动 ING，在插件列表中确认版本与插件名；需要设置页的插件可在 Tools 页打开对应页面。

升级/安装时特别注意：

- `Ship&FleetAdvancedStatus` 的压缩包文件名用 ASCII 的 `ShipAndFleetAdvancedStatus-1.3.1.zip`，解压后的目录为 `Ship&FleetAdvancedStatus/`。如果之前装过 **ShipCapabilities**，请先删除整个 `<ING>\Plugins\ShipCapabilities` 目录，避免同一 GUID 的旧 DLL 和新 DLL 同时加载。升级时删除旧目录后把新目录复制过去即可；GUID 保持不变。
- `UseItemCheck` 必须复制整个插件文件夹，包含 `icons/` 和 `item_positions.json`。只复制 DLL 会没有图标和位置表。
- `EquipmentIconFix` 需要把 `icons/`、`variants/` 与 DLL 一起放入插件目录；`QuestEnhance` 的 `QuestRequirements.json`、`BasicString.json` 是默认可替换数据，升级时请保留你自己改过的版本。
- 从旧 `SortieTabLayout` 升级 `TabLayout` 时，请先删除 `<ING>\Plugins\SortieTabLayout` 目录；两个插件 GUID 相同。
- 安装 `UseItemCheck` 的 `item_positions.json` 可在 `<ING>\Plugins\UseItemCheck\item_positions.json` 直接编辑，页面打开时约 1 秒后生效；默认值已内嵌在 DLL 中，文件丢失或格式错误时会回退显示警告。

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
    RoutePrediction/
    ExpeditionCheck/
    SlotItemCheck/
    NosakiAlarm/
    UseItemCheck/
    Ship&FleetAdvancedStatus/
```

每个插件目录内保留：

- C# 源码和 `AssemblyInfo.cs`；
- `build.ps1` / `build.cmd`；
- `tests/` 下的测试源码和 `run-tests.ps1`（部分还有 `run-tests.cmd`）；
- 必要的构建/运行资源。

主要附加资源：

- `EquipmentIconFix/`：`equipment_icon_base.json`（编译时嵌进 DLL 的基础图标包）；`icons/`、`variants/` 发行使用的最终 SVG（源码包中来自同版发行资源）。
- `QuestEnhance/`：默认 `QuestRequirements.json`、`BasicString.json`、`quest_ship_classes.json`，以及生成/维护脚本 `tools/generate_quest_ship_classes.py`。
- `RoutePrediction/`：`routes.json` 与 `icons/node/` 的路线图节点图标。
- `ExpeditionCheck/`：`expedition_req.json`。
- `UseItemCheck/`：`item_positions.json`、`icons/common_itemicons_id_N.png`、`assets/common_itemicons.png`、`assets/common_itemicons.json` 和切片脚本 `tools/slice_itemicons.py`。
- `Ship&FleetAdvancedStatus/`：`ship_master.json` 与 `tools/extract_ship_master.py`。
- 第三方声明：`RoutePrediction/`、`ExpeditionCheck/`、`NosakiAlarm/` 下的 `THIRD_PARTY_LICENSE.txt` / `THIRD_PARTY_NOTICES.txt`。

源码包**不包含**以下非必要内容：

- ING 的源码、参考程序集、反编译或二进制文件（不能作为本插件代码的一部分再分发）；
- `_reference`、`_tmp`、`_upload` 下的临时测试工程、探针程序与上传物；
- 已编译的 `dist` / release 包（它们作为上面的独立 release zip 提供）；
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
| `RoutePrediction` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Newtonsoft.Json.dll` |
| `ExpeditionCheck` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Newtonsoft.Json.dll` |
| `SlotItemCheck` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Sakuno.UserInterface.dll`、`HeavenlyWind.exe`、`Newtonsoft.Json.dll` |
| `NosakiAlarm` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Sakuno.UserInterface.dll`、`HeavenlyWind.exe` |
| `UseItemCheck` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Newtonsoft.Json.dll` |
| `Ship&FleetAdvancedStatus` | `HeavenlyWind.Base.dll`、`HeavenlyWind.Extensibility.dll`、`HeavenlyWind.Game.dll`、`Sakuno.Base.dll`、`Sakuno.UserInterface.dll`、`Newtonsoft.Json.dll`、`HeavenlyWind.exe` |

测试运行器还会从同一个 `-IngDir` 复制它们运行所需的 ING/Sakuno/Fiddler 程序集；因此直接把 `-IngDir` 指向完整 ING 安装目录最省事。

构建输出默认写到仓库根目录的 `dist\<插件名>\`，测试运行时生成 `_tmp\<插件名>-tests\`。

### 5.2 打包时的验证

本次打包前（2026-12-26）使用各插件的默认测试脚本重新构建并运行了全部 11 个插件，全部通过。`EquipmentIconFix` 另有 `tests\DataStoreIntegrationTest.cs` 开发集成测试，需要 ING 运行时副本，默认不随 `run-tests.ps1` 自动运行。

`UseItemCheck` 的 `item_positions.json` 和 `icons/` 是运行与构建必需资源；`EquipmentIconFix` 的 `icons/`、`variants/` 主要供释出/自定义图标合并使用，构建时只需 `equipment_icon_base.json`。

## 6. 各插件使用要点

### 6.1 GameViewFix

- 不需要设置页；发行包只有 DLL。
- 通过 ING 已加载的 FiddlerCore 事件，在游戏页面 HTML 送到浏览器前注入适配规则（DMM 游戏页、DMM iframe、kcs2 游戏页）。
- 安装并重启 ING 后进入游戏，等待 ING 自动提取游戏画面；预期只看到固定尺寸的游戏画面，没有滚动条，不会露出游戏画面之外的网页内容。
- 若插件列表里有 GameViewFix 但效果没有变化，先确认页面被 DMM 新结构替换时 ING 打开了 1.17 legacy 版、插件 DLL 位于 `Plugins\GameViewFix\`，并查看 ING 日志中的 `[GameViewFix]` 相关行。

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

- Tools → `布局记忆`：
  - `出击 Tab 使用`：`A. 横版布局` / `B. 竖版布局`，默认 B；只改出击 Tab 内 Battle / Battle.Information 的原生模板。
  - `启动时恢复出击 Tab 停靠`：第一次把出击 Tab 手动拖到主窗口右侧分栏并调整宽度后自动记录，之后启动自动恢复；把出击 Tab 拖回下方 GameInformation 标签栏会清除记录。
  - 1.2.0 起同时记住右侧分栏中的工具页，下次启动自动恢复；工具按 Tools 显示名识别，插件重命名工具时旧记录不会自动迁移。
- 停靠恢复只支持主窗口内右侧分栏，不处理撕出的独立 `TabWindow`；宽度按像素（DIP）保存。
- 旧 `SortieTabLayout` 设置 key 会自动迁移；需删除旧的 `Plugins\SortieTabLayout` 目录。

### 6.5 QuestEnhance

- Tools → `任务插件设置` 页面，按四张卡片分组：
  - **屏蔽任务**：总开关、任务数字 ID（`api_no`）输入/添加、已屏蔽列表与移除；
  - **任务显示**：`启用文本替换（BasicString 任务描述）` 与 `启用检查阵容（第一舰队任务编成）`，两项均默认关闭，打开后即时保存并生效；
  - **Kanxy 数据**：填写 Kanxy.exe 目录（例如 `D:\Kanxy`），点击“读取 QuestRequirements.json”；支持目录根部或 `Files` 子目录；
  - **任务状态**：重置当前任务状态，等待重新打开游戏内任务界面获取数据。
- 总开关、屏蔽 ID 列表、Kanxy 目录和两个功能开关保存到 `DataStore`：
  - `questenhance.block.enabled`
  - `questenhance.block.ids`
  - `questenhance.kanxy.directory`
  - `questenhance.features.textreplacement`
  - `questenhance.features.fleetcheck`
- 屏蔽任务在 Fiddler `BeforeResponse` 阶段处理所有 `api_get_member/questlist` 响应：移除 `api_list` / `api_c_list` 顶层匹配的 `api_no`，保留内部奖励选择项，不修改 `api_count` / `api_exec_count` 等计数字段；改写后的响应保持 ASCII 转义。ING 侧同时过滤 `QuestsViewModel` 任务快照和被屏蔽任务的 `Quest.Dummy` 占位。
- 修改设置后 ING 任务面板立即刷新；浏览器内已经打开的游戏原生任务界面需要重新打开（重新请求 questlist）才应用新设置。
- `api_tab_id=0` 的完整任务列表仍会自动覆盖当前任务表；这是独立于屏蔽开关的行为。
- 阵容检查与文本替换的详细条件、数据文件格式和日志见发行包 README；阵容检查在数据库缺少条目时生成 `QuestRequirements.missing.json`，关闭时不会继续写入。
- 屏蔽仅过滤客户端收到的数据，服务器端任务状态不变。被屏蔽任务在游戏原生界面中的分页/计数表现需按实际 ING 版本观察；如异常可关闭总开关恢复。

### 6.6 RoutePrediction

- Tools → `航线预测`：针对通常海域 1-1～7-5（37 图），读取当前第一舰队、装备和 LoS，按带路规则显示预测路线、概率和分歧点。
- 支持手动分歧、查看敌舰编成和 WPF 路线图；不显示游戏底图，使用节点示意图标。
- 页面可切换海图/阶段；不包含活动海域或未纳入规则库的新海域。算法与限制见发行包 README / 许可证声明。

### 6.7 ExpeditionCheck

- Tools → `远征检查`：对第 2/3/4 舰队逐项检查等级、编成、鼓桶、火力/对空/对潜/索敌、士气、补给，并计算大成功概率。
- 远征名使用日文原名；页面列表/详情使用平滑滚动。数据来自 ING 已解析的游戏数据，不会额外向服务器请求。
- 要求/规则来源见 `THIRD_PARTY_NOTICES.txt` 与发行包 README。

### 6.8 SlotItemCheck

- Tools → `装备数量检查`：可创建多个自定义清单（标题、若干装备 ID 和目标数量）。
- 支持只读/编辑模式、检查完成后的装备图标/名称与 `未上锁X(未装备Y/已装备Z) 状态` 行、新建/删除/上下移动；清单保存在 ING 的 DataStore 中。
- 页面字号和配色按 ING 原生风格调整，滚动采用平滑滚动。

### 6.9 NosakiAlarm

- 无 Tools 页。根据 `harborTimer.ts` 的野埼给粮判定，在舰队总览（远征栏）中野埼旗舰所在舰队行显示装备图标类型 34 + 倒计时。
- 1.0.2 修正回港 15～30 分钟重置，并根据队伍到 54 的剩余回数决定是否显示 30 分钟（51 以上只显示 15 分钟）；字号为 14。
- 仅视觉提示，不修改游戏数据。

### 6.10 UseItemCheck

- Tools → `道具一览`，从上到下为 Pick up、通常（4×8）、扩张（4×5）、期间限定（13 项）；有其他未配置位置但实际持有的道具时，底部出现“其他持有”。
- 图标来自服务器最新 `common_itemicons` 切出的 `icons/common_itemicons_id_N.png`；格子显示图标与右下角当前数量，悬停可看名称、ID、数量。
- 每格右上角 `☆` 点击加入 Pick up，`★` 再点取消；选择顺序存入 DataStore 的 `useitemcheck.pickup.ids`，重启后保留。
- 旧隐藏 ID 规则取消；仅油/弹/钢/铝（ID 31～34）不显示。高速修復/高速建造/開発/改修数量取 `api_material`（ING `Port.Materials`），甲種勲章取 `api_basic.api_medals`。
- 1.1.1 起，応急修理要員、応急修理女神、秋刀魚の缶詰、戦闘糧食、洋上補給、戦闘糧食(特別なおにぎり) 数量改从 ING `Port.Equipment` 按对应装备主数据 ID（42、43、150、145、146、241）统计，包含已装备在舰船上的实例。
- 期间限定 13 项：62、68、72、80、85、86、87、88、89、90、93、96、97；从通常/扩张柜格中移出，统一列在底部。
- `item_positions.json` 与 DLL 同目录，可直接编辑 `standard`/`expanded` 的行数组与 `limited` ID 列表；0 表示空位，默认每行 5 个期间限定，修改后约 1 秒生效。JSON 无效时回退内嵌默认布局并在页面显示警告。
- 图标素材快照来自 2026-12-26 获取的服务器 `kcs2/img/common/common_itemicons.png` / `.json`（文件日期 2026-12-18，72 个 frame）；可用 `tools/slice_itemicons.py` 重新切片。

### 6.11 Ship&FleetAdvancedStatus（原 ShipCapabilities）

- 当前版本 1.3.1；插件列表显示名、安装目录和 DLL 文件名已改为 `Ship&FleetAdvancedStatus` / `HeavenlyWind.Plugin.Ship&FleetAdvancedStatus.dll`；GUID 保持不变，源码标识为 `ShipAndFleetAdvancedStatus`。
- 在舰队详情每个舰娘行的舰名与等级之间追加能力图标区域：先制对潜、对空CI、对空喷进弹幕；在 cond 与燃料/弹药条之间追加射程；在舰队顶部追加触接率、夜侦率、舰队对空CI、烟幕下拉模块；总属性值下拉追加 TP / TP(战车)。
- Tools → `更多参数`：10 个独立显示开关，默认全开，关闭后对应项目隐藏；关闭三个能力图标时预留列收起，关闭射程时射程列收起，cond 列保持原生 30 DIP。设置保存到 DataStore 的 `shipandfleetadvancedstatus.display.*`，旧的 `shipcapabilities.display.*` 会在升级时回退读取。
- 1.3.1 的射程布局：cond 保持原生 30 DIP 宽度与 3 DIP 左间距；射程列从 30 DIP 起步，只有 `超長+` 等更长文字才自动加宽（共享列对齐）。射程字号 13 DIP。
- 升级时必须删除旧的 `<ING>\Plugins\ShipCapabilities` 目录，再把新目录复制到 `<ING>\Plugins\Ship&FleetAdvancedStatus`。
- 详细算法、计算来源和日志说明见发行包 README 与源码注释；更长的算法对照笔记仍保留在工作区的源码目录中，本源码包未包含。

## 7. 运行影响与安全提示

- 这些插件运行在 ING 进程内，使用 ING 的插件机制、WPF 视觉树、DataStore 或已加载的 FiddlerCore 事件。
- `GameViewFix` 通过 Fiddler 改写游戏页面 HTML；`QuestEnhance` 通过 Fiddler 改写 questlist API 响应；`EquipmentIconFix` 写 ING `Local\DataStore.db` 的 `equipment_icon` 项；`UseItemCheck`、`TabLayout`、`Ship&FleetAdvancedStatus` 等把各自的显示/布局设置写入 ING DataStore；其它插件主要操作 ING 内存中的视图/数据模型。
- 本仓库不包含 ING、FiddlerCore 或其它第三方软件的源代码或二进制文件；构建 ING 插件所需的 ING 程序集由使用者从自己的 ING 1.17 安装获取。请遵守相应软件的许可/使用条款。
- 这些插件针对 ING 1.17 legacy 的内部结构编写；ING 更新后内部类型、XAML、API 或 Fiddler 处理方式可能变化，插件可能需要调整。

## 8. 说明

- 除 `GameViewFix` 外，发行包内的 `README.txt`（`EquipmentIconFix` 还包含图标目录说明）提供该插件更详细的使用与限制说明；本 README 是整套源码/发行包的统一说明。`GameViewFix` 发行包只包含 DLL，安装与使用说明以本文件为准。
- 完整性校验见同目录 `SHA256SUMS.txt`。
