# AGENTS.md

这份文档用于指导编码代理在本工作区内协作开发。

## 项目概览

DataAbyss 是一个 Unity 6 项目，外部配套 FairyGUI 工程和 Excel 配表源。

- Unity 工程：`DataAbyssUnity`
- FairyGUI 工程：`DataAbyssFariyGUI`
- Excel 配表目录：`Excel`

当前 Unity 工程版本为 `6000.4.7f1`。构建场景包括：

- `Assets/Scenes/Launcher.unity`
- `Assets/Scenes/Game.unity`

## 重要目录

- `DataAbyssUnity/Assets/Scripts/DataAbyss`：项目核心玩法、数据、UI 逻辑和管理器代码。
- `DataAbyssUnity/Assets/Scripts/Utils`：通用工具类，例如单例、对象池、随机工具和序列化辅助类。
- `DataAbyssUnity/Assets/Import/Data`：由配表流程生成的 JSON 数据和 ScriptableObject 资源。
- `DataAbyssUnity/Assets/Import/DataScripts`：由 Excel 生成的 C# 数据模型文件。
- `DataAbyssUnity/Assets/Import/FairyGUI`：由 FairyGUI 发布流程生成的 C# 绑定代码。
- `DataAbyssUnity/Assets/Resources`：FairyGUI 发布后的运行时包，目前包含 `UI_fui.bytes`。
- `DataAbyssUnity/Assets/FairyGUI`：项目内置的 FairyGUI 运行时和编辑器源码。除非任务明确要求修改 FairyGUI 运行时，否则把它当作第三方代码处理。
- `DataAbyssUnity/Assets/Plugins/Axe`：Excel 导出和导入工具。
- `DataAbyssFariyGUI/assets/UI`：FairyGUI 源 UI 包。
- `Excel/Config.xlsx`：生成配置数据的源工作簿。

## 生成文件

处理生成产物时要格外小心：

- `Assets/Import/DataScripts/*.cs` 由 Excel 配表流程生成。
- `Assets/Import/Data/*.json` 和 `Assets/Import/Data/GameConfig.asset` 由数据流程生成或刷新。
- `Assets/Import/FairyGUI/UI/*.cs` 由 FairyGUI 发布流程生成。
- `Assets/Resources/*_fui.bytes` 由 FairyGUI 发布流程生成。
- Unity 自动生成的 `Library`、`Temp`、`obj`、`Logs`、`UserSettings` 不要手动修改。

优先修改源文件，而不是直接修改生成文件：

- 如果要改 UI 布局或生成 UI 类，优先修改 `DataAbyssFariyGUI` 下的 FairyGUI 工程并重新发布；手写扩展逻辑放在 `Assets/Scripts/DataAbyss/UI` 的 partial class 中。
- 如果要改数据结构或配置值，优先修改 `Excel/*.xlsx`，然后在 Unity 中运行菜单 `Tools/LoadFromExcel`。

## 数据流程

Unity 编辑器菜单 `Tools/LoadFromExcel` 的实现位置：

- `DataAbyssUnity/Assets/Scripts/DataAbyss/Data/Database.cs`

该流程从 `../Excel` 读取源表，将 JSON 写入 `Assets/Import/Data`，并将生成的 C# 数据模型写入 `Assets/Import/DataScripts`。

如果生成的数据脚本发生变化，该工具会提示等待脚本编译并再次导入，同时请求脚本重载。此时应等 Unity 编译完成后，再运行一次 `Tools/LoadFromExcel`。

运行时和编辑器反序列化使用 `System.Text.Json`，并配合项目工具类和 Axe 工具中的自定义 converter。

## UI 流程

FairyGUI 发布配置位于：

- `DataAbyssFariyGUI/settings/Publish.json`

当前发布目标：

- 运行时包输出：`DataAbyssUnity/Assets/Resources`
- 生成 C# 绑定输出：`DataAbyssUnity/Assets/Import/FairyGUI`
- 生成类名前缀：`UI_`
- 生成成员名前缀：`m_`

手写 UI 行为应放在以下目录的 partial class 中：

- `DataAbyssUnity/Assets/Scripts/DataAbyss/UI`

现有示例：

- `UI_Launcher` 将开始按钮绑定到 `Persistence.Instance.LoadScene("Game")`。
- `UI_Main` 初始化虚拟循环列表。

## 运行架构要点

- `Persistence` 继承自 `MonoSingletonBase<Persistence>`，并通过 `DontDestroyOnLoad` 跨场景保留。
- `Persistence.Awake` 会加载 FairyGUI 的 `UI` 包，调用 `UIBinder.BindAll()` 绑定生成类，并创建幕布 UI。
- `Game` 继承自 `MonoSingletonBase<Game>`，负责游戏场景状态和主界面引用。
- 存档和读档入口在 `DataAbyss.Data.SaveData`。
- 当前存档会写入 `Assets/SavedData.json`，方便开发期间查看。

## 编码约定

- 项目代码保持使用现有命名空间：`DataAbyss.Data`、`UI`、`Utils`。
- FairyGUI 行为逻辑遵循现有 partial class 模式。
- 优先使用小而直接的 MonoBehaviour 或数据类，不要过早引入大范围抽象。
- 重命名 Unity 序列化字段时要谨慎，避免破坏场景、Prefab、ScriptableObject 或生成资源里的引用。
- 周围代码已经使用 UniTask 时，异步 Unity 流程也优先使用 UniTask。
- 除非任务明确要求，不要修改第三方代码或生成文件。

## Unity 工作流

通过 Unity MCP 操作项目时：

1. 修改场景前先检查 `mcpforunity://editor/state`。
2. 确认当前活动场景，以及场景是否有未保存改动。
3. 优先使用 `manage_scene`、`manage_gameobject`、`manage_components`、`read_console` 等 Unity 工具，不要手写 scene YAML。
4. 修改脚本后等待 Unity 编译，并检查 Console 是否有错误。
5. 场景或视觉改动完成后，根据需要用层级查询或截图验证结果。

通过工具加载场景时使用这些路径：

- `Assets/Scenes/Launcher.unity`
- `Assets/Scenes/Game.unity`

## 验证方式

- 用 Unity `6000.4.7f1` 打开并编译项目。
- 检查 Unity Console 是否有编译错误。
- FairyGUI 改动后从 FairyGUI 发布，并确认生成产物按预期更新。

## 依赖说明

Unity Package Manager 依赖包括：

- `com.cysharp.unitask`
- `com.unity.render-pipelines.universal`
- `com.unity.inputsystem`
- `com.unity.ai.navigation`
- `com.unity.test-framework`
- `com.coplaydev.unity-mcp`
- `com.github-glitchenzo.nugetforunity`

NuGet 包由 `DataAbyssUnity/Assets/packages.config` 跟踪，其中包括 `System.Text.Json`、`Sylvan.Data.Excel`、`Sylvan.Data.Csv`、`Microsoft.Extensions.FileSystemGlobbing` 和 `morelinq`。

## 代理安全规则

- 不要手写 Unity scene 或 prefab YAML，除非 Unity 工具不可用且改动非常小、非常明确。
- 删除或覆盖用户创建的场景改动前，必须先确认 dirty state。
- 不要修改 `Library`、`Temp`、`obj`、`Logs` 或 package cache 内容。
- 让改动范围保持在当前任务需要的功能或修复内。
- 如果生成文件看起来有问题，先定位它的源流程。
- 没有实际编译或运行 Unity 时，不要声称已经完成对应验证；应明确说明未验证项。
