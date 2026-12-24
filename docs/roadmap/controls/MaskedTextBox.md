# MaskedTextBox

本页任务表只列未完成范围；代码完成子项标记在[已完成任务](#已完成任务)，任务 ID 与验收状态均不因整理改变。直接 TextBoxBase 层级、真实 MaskedTextProvider 模型、掩码输入与验证已完成本轮确定范围，完整逐成员验收仍开放。

[完整 API 与继承基线](../api/MaskedTextBox.md) · [任务索引](../README.md) · [依赖顺序](../execution.md) · [验证门槛](../validation.md) · [平台要求](../platforms.md)

固定基线为 .NET 10.0.11。Windows、Linux、macOS 分别验收，当前没有完整逐控件 98% 结论。

## 2026-11-11 M0 代码状态

- ✅ `MaskedTextBox-001`：`MaskedTextBox` 已直接继承 `TextBoxBase`，提供标准 mask/provider 构造、只读 provider 快照、Culture/FormatProvider、MaskFormat/InsertKeyMode 及事件参数契约。
- 🟡 `MaskedTextBox-002～008`：已接入真实 `MaskedTextProvider` 的空掩码、替换/插入/删除、选区、提示符/密码显示、拒绝策略、剪贴板消息和 AOT 安全的已知类型验证；完整官方成员、IME/Designer/平台行为仍未关闭。
- 2026-12-24 M0 轻量回归：补充默认值、`MaskCompleted`/`MaskFull`、提示符/密码显示、`AllowPromptAsInput` 拒绝和 `TextChanged` 边界。`MaskedTextBox-003`、`MaskedTextBox-004` 的确定范围代码已接入，真实焦点/失焦、剪贴板和窗口行为仍按父项后置验收。
- PASS：5 项无窗口模型回归；`net10.0`/`net10.0-windows` 定向编译通过；当前集成 Release 编译 0 错误。真实窗口、Designer、完整 AOT 运行和跨平台验收为 NOT_RUN。
- 2026-12-24 M0 接续补充输入通知边界、InsertKeyMode 的有效模式切换、可派生拒绝事件参数、拒绝/`TextChanged`/`MaskChanged` 重入保护和已知类型 `Enum.TryParse` AOT 路径。合并定向回归包含新增 7 项并通过；真实输入、IME、剪贴板、Designer、AOT 运行和平台行为仍未验收。

## 按依赖排序的任务

标记：✅ 代码完成；🧪 验收通过（有兼容证据）；🚧 正在编码；🟡 已有实现但不完整或未验收；⬜ 待实现/待验收；🔎 待验证；🚫 平台不可等价（不代表完成）。P0 先修层级/阻塞，P1 完成常用契约，P2 补边界/高级场景，P3 完成平台与发布验收。

| 任务 | 优先级 | 状态 | 具体范围与完成条件 |
|---|---|---|---|
| MaskedTextBox-001 | P0 | ✅ | 已改为 `MaskedTextBox : TextBoxBase`；补标准构造重载、空掩码私有模型、只读 `MaskedTextProvider` 快照、Culture/FormatProvider 与相关枚举/事件参数类型。真实 UI/Designer/AOT 运行仍按父项验收。 |
| MaskedTextBox-002 | P1 | 🟡 | Mask=空字符串从存值改实际模型；标准掩码字符、必填/可选、文字转义、大小写与区域分隔符逐个用真实 WinForms 输入记录验收。 |
| MaskedTextBox-003 | P1 | ✅ | 已实现并通过无窗口模型回归：Text、TextLength、SelectedText、MaskCompleted、MaskFull、TextMaskFormat、CutCopyMaskFormat 以及提示符/文字显示规则。真实窗口剪贴板和平台验收仍按父项后置。 |
| MaskedTextBox-004 | P1 | ✅ | 已实现并通过无窗口模型回归：PromptChar、PasswordChar、UseSystemPasswordChar、AllowPromptAsInput、HidePromptOnLeave 的默认值、参数校验、拒绝路径和显示刷新。真实焦点/失焦及原生输入行为仍按父项后置。 |
| MaskedTextBox-005 | P1 | ⬜ | AsciiOnly、SkipLiterals、ResetOnPrompt、ResetOnSpace、RejectInputOnFirstFailure；插入/删除/覆盖、跳过字面量、部分失败粘贴与替换选区的确切结果。 |
| MaskedTextBox-006 | P1 | 🟡 | 已补 `InsertKeyMode`、`IsOverwriteMode` 和 `IsOverwriteModeChanged` 的确定范围通知及 Insert 键处理，非法输入后的光标/选区和代码赋值完整联动仍待。 |
| MaskedTextBox-007 | P1 | 🟡 | 已补 `MaskInputRejected`/`TextChanged`/`MaskChanged` 的部分参数、事件顺序和回调重入保护；`BeepOnError`、多字符拒绝次数及全部输入场景仍待。 |
| MaskedTextBox-008 | P1 | 🟡 | 已补 `TypeValidationEventArgs` 可派生/可空类型契约和已知基础类型、枚举的 AOT 安全转换路径；`ValidateText`、取消失焦验证、格式失败和真实输入仍待。 |
| MaskedTextBox-009 | P2 | ⬜ | ReadOnly、TextAlign/TextAlignChanged，以及 MaskedTextBox 对 Multiline/AcceptsTab/MaxLength/WordWrap/Undo 等成员的限制和隐藏元数据，不能沿用 TextBox 的任意行为。 |
| MaskedTextBox-010 | P2 | ⬜ | 中文输入法、emoji、代理对、双向文字、文化切换、粘贴/剪切/快捷键；原生预编辑期间不替换未提交字符。 |
| MaskedTextBox-011 | P3 | ⬜ | Designer 中 Mask/PromptChar/Culture 初始化往返；AOT 实际输入/类型验证、三平台文本可访问性、Dispose 验证回调与资源释放。 |
| MaskedTextBox-CLOSE | P3 | ⬜ | 对照 API 清单逐个关闭剩余属性、事件、方法/重载与受保护兼容点；属性写入后读回、通知顺序/取消/重入、默认值、异常、未建句柄/重建/释放后行为分别有证据。Windows 与两原生平台各出属性/事件/行为分子分母，未验收项不能标🧪 验收通过。 |

## 三平台的原生实现评估

**Windows**：使用 EDIT 作为输入宿主，托管 MaskedTextProvider 执行与 WinForms 相同掩码规则；WM_CHAR/粘贴/IME 提交与选择替换统一进入掩码模型，更新宿主时避免 EN_CHANGE 递归。不依赖运行时生成验证代理。

**Linux / GTK4**：GtkEntry 负责原生输入、光标、剪贴板和输入法；insert-text/delete-text/changed 与 MaskedTextProvider 绑定，GTK 字符偏移和 .NET UTF-16 索引转换必须单测；不能简单在每次 changed 后整串重写破坏预编辑。

**macOS / AppKit**：NSTextField + delegate/formatter 与相同 MaskedTextProvider 模型；shouldChangeTextInRanges 或编辑验证只处理已提交文本，尊重 marked text。NSFormatter 本身不等价 WinForms 掩码语言，不应直接替代且改变语义。

跨平台工作排在 Windows 行为基线与该类最小原生试验之后。先复用同一公共 WinForms 类型与状态模型，在库内封装平台差异；本路线不要求新增平台项目或公开抽象。每平台至少覆盖：默认值/边界，代码与用户修改双向同步，事件顺序/取消/重入，键盘/输入法（适用时），DPI/RTL/本地化，无障碍，创建/重建/释放，AOT 实际运行；纯编译或仅显示窗口不足以通过。

验收口径：基线固定为 .NET 10.0.11 WinForms。Windows 的公开属性、公开事件、行为场景分别 ≥98%；Linux/macOS 在逐项确认的可移植分母中分别 ≥98%。每个重载、访问器、事件参数与行为场景独立登记，继承成员不遗漏；签名同名、字段存值、任务写完均不能作为通过分子。原生外观差异与 Windows 专属成员保留在清单中，不能用“平台不可等价”自动划掉普通业务需求。当前各项尚无完整对照证据，不发布已达标百分比。

## 已完成任务

本轮 `MaskedTextBox-001`、`MaskedTextBox-003`、`MaskedTextBox-004` 的定义范围已在上方任务表标记 ✅；完整控件父项及其余成员仍开放。变更历史统一见根目录 [CHANGELOG](../../../CHANGELOG.md)。

## 官方依据

- [WinForms MaskedTextBox API（.NET 10）](https://learn.microsoft.com/dotnet/api/system.windows.forms.maskedtextbox?view=windowsdesktop-10.0)，精确签名以本机 10.0.11 引用程序集生成的 API 清单为准。
- [Windows 原生控件参考](https://learn.microsoft.com/windows/win32/controls/edit-controls)。
- [GTK4 Entry](https://docs.gtk.org/gtk4/class.Entry.html)。
- [AppKit nstextfield](https://developer.apple.com/documentation/appkit/nstextfield)。
