# 原生跨平台：实现选择与进入条件

Windows 兼容优先推进；Linux/macOS 先做受限原型，确认可行再扩展全部控件。原型不是另一套产品 API。用户接受的“可移植 ≥98%”仍要求真实事件、属性和行为，不能靠平台空实现通过。

产品约束以根目录 [PROJECT_REQUIREMENTS.md](../../PROJECT_REQUIREMENTS.md) 为准；本文把这些要求落实到现有 XPL 规划，不改变当前编码批次归属。

跨平台后端的直接学习结论和实现边界见[平台后端方法](platform-backend-method.md)。Lumina 只学习 libui-ng 的 C ABI、公共语义、平台后端和生命周期分离方式，不链接、调用或依赖 libui-ng。实际平台实现继续由 Lumina 自己的 C#、Win32、GTK4、AppKit 和必要的内部 native C ABI 维护，并继续保留 WinForms 公共 API、Designer/resx、托管布局和按 OS/RID 选择 Drawing 提供者的约束。

本页的 GTK4、AppKit、Cairo/Pango 和 CoreGraphics/CoreText 仍是原型候选。源码组织、编译通过和无窗口探针不能代替目标平台的真实窗口、资源、输入、AOT 和释放验收。

## 已确定的 Drawing 依赖策略

用户于 2026-10-15 确定：Windows 不引入自有 Drawing 包、wrapper 或 facade，直接使用官方 `System.Drawing.Common`；Linux 才使用自有实现。Linux 的 PackageId 为 `Lumina.Drawing.Common`，公共命名空间保留 `System.Drawing`；AssemblyName 优先验证 `System.Drawing.Common`，完整身份与发布方案通过 XPL-002 后冻结。包名与程序集名分别管理，同名不等于完整二进制兼容。

| 目标 | Drawing 选择 | 规划要求 |
| --- | --- | --- |
| Windows / net10.0-windows | 官方 Common | 真实 WinForms 与 VS 设计器 |
| Windows / net10.0 | 官方 Common，不引入自有 Drawing | Lumina.Forms / Native AOT；不能将此 TFM 判作 Linux |
| Linux / net10.0 | 自有 Common | 完整身份、传递依赖、资源、GTK4 原生消费及本机 AOT 验证 |
| macOS / net10.0 | 后续验证自有提供者与系统框架适配 | AppKit 原型与 Mac 运行证据独立记录 |

按部署 OS/RID 和明确的无 RID 策略选择提供者，不能依据构建宿主 OS。应用、Lumina.Forms、扩展库、资源生成与发布须形成同一依赖图；Linux 需要排除传递官方资产并检查 SystemEvents 等子依赖。类型身份还涉及版本、公钥标记、BCL forwarder 和消费方 TypeRef，不能仅以同名 DLL 或 using 判断兼容，也不能依赖 `runtimes/{rid}/ref` 自动切换编译引用。

XPL-001～XPL-003 继续承担类型、资源和真实运行的进入条件：保留官方 Primitives 身份、原始 Designer/resx，验证转换器、旧类型名、Font/Bitmap/Icon/ImageList 和裁剪。Windows 的最小官方 AOT、资产选择和身份 stub 探针不代表 Linux Drawing 或 GTK/AppKit 后端已实现；现有任务状态保持独立。

首个 Drawing 交付按真实 Lumina.Forms、应用与 Designer 需求冻结必需子集；完整清单用于缺口披露和后续分批实施，不要求先实现全部 Drawing 类型再接原生控件。真实依赖/身份通过后确定程序集方案，资源及 Linux 原生控件消费、本机 AOT 通过后才扩面；若同身份路线不能形成可维护闭环，明确修订身份与迁移方案，不能用空行为保住透明替换的称呼。

| 领域 | Windows | Linux | macOS |
| --- | --- | --- | --- |
| 窗口/基础控件 | HWND、USER32、COMCTL32 | GTK4 的 GtkWindow/GtkWidget，GMainContext | AppKit NSWindow/NSView/NSControl，NSApplication |
| 主循环/UI线程 | GetMessage/TranslateMessage/DispatchMessage 与投递 | GLib 主上下文投递，不能由 Task.Run 操作 GTK | AppKit 主线程/主 run loop，target-action/delegate |
| 菜单/对话框 | HMENU、系统公共对话框 | GtkPopoverMenu、GtkFileDialog 等 | NSMenu、NSOpenPanel/NSSavePanel/NSAlert 等 |
| 表格/树 | ListView/TreeView 原生；DataGridView 需托管组合 | GtkColumnView/GtkListView/GtkTreeListModel | NSTableView/NSOutlineView |
| 可访问性 | 控件默认实现 + UIA/MSAA 补足 | GtkAccessible/AT-SPI | NSAccessibility |
| 自定义绘制 | GDI/GDI+ 等现有契约 | Cairo/Pango 与 GTK snapshot 的适配需验证 | CoreGraphics/CoreText 与 NSView 绘制适配需验证 |

以上是候选实现，**不是已实现状态**。GTK 的样式是 Linux 工具包原生；不承诺每个桌面环境外观完全相同。AppKit 组合必须使用系统控件，不将 NSTableView/NSOutlineView 等同于完整 DataGridView/TreeView。表格虚拟化、编辑、数据绑定、事件顺序仍由库对齐。

2026-10-16 · 批次024新增Windows官方Drawing背景图像五布局、真实父子HWND透明/alpha、DC裁剪/父Graphics状态与失效传播证据。21场景307行JIT/实际AOT全同；屏幕GetDC(0)/ClientToScreen/GetPixel与PRINTCLIENT位图分列，非同比例尺寸区分Stretch/Zoom。无HWNDdirect场景仍仅证明不建窗/状态寿命，高对比设备切换、完整Designer资源/绘制及GTK4/AppKit未完成。相对参考16行关闭增强差异、023 custom Param四差异/GetLParam IL3050和默认palette三差异保留；XPL-001～003不由本批关闭，见[024](batches/024.md)。

2026-10-16 · 批次025补充Windows native边界证据：Control/Form/WindowsFormsSynchronizationContext的unmanaged WindowProc在callback异常、`WM_NCDESTROY`清理失败和默认过程之间保持边界，8场景JIT/AOT全部正常退出；这只推进Windows现有后端的有限生命周期范围，不代表Linux GTK4或macOS AppKit代码/设备验收已完成。XPL-001～003及跨平台原生后端仍保持原状态，见[025](batches/025.md)。

2026-10-16 · 批次022历史字体消费证据：基础托管继承、TextBox真实LOGFONT及每Control独占HFONT创建/替换/失败重建/销毁有JIT与实际AOT/独立资源测试。完整Font/DPI/Designer资源和GTK4/AppKit未因此完成，基础UserPaint与默认theme当时的差异保存在[022](batches/022.md)。

2026-10-16 · 批次026：Windows已有队列/资源边界继续完成Control-05c/08c；25标准场景有9个相对参考的明确增强，另7历史Task仅Lumina，32场景JIT/实际AOT全同；Demo实际窗口/复选框/正常退出/原始HWND失效通过。探针Container.Add仍有IL2026/TypeConverter IL3053，不能据此关闭资源/Designer或XPL-001～003。Windows仍官方Drawing10.0.0；GTK4/AppKit对应代码与本机验证继续待办，不把Windows结果充作跨平台验收，见[026](batches/026.md)。

2026-10-16 · 批次027：Windows坐标/捕获与基础鼠标消息/参数已实现明确范围，25共同场景有5项参考差异、1项JIT/AOT异常文本差异。LockScreenBackstopFrame使真实WindowFromPoint命中失败；程序SendMessage/BM_CLICK/Capture与Demo正常关闭可复现，不能替代物理点击验收。Windows两目标继续官方Drawing10.0.0；本批未实现GTK4/AppKit或Wayland全局坐标等平台适配，跨平台运行仍待办，见[027](batches/027.md)。

2026-10-17 · 批次029：Windows自动转移/程序验证有实际JIT与Native AOT运行；最终关闭LostFocus的33行JIT-AOT差异及额外WM_QUIT保留，不能称严格全同。Windows官方Drawing10.0.0、固定双目标和原始Designer/resx保持，GTK4/AppKit/Unix资源及本机AOT仍待实现/验收。用户要求本批后停止，不启动平台后续任务，见[029](batches/029.md)。

2026-10-16 · 批次028：Windows程序Focus/Select/原生焦点与嵌套活动链有30场景JIT/实际AOT对照，全部同JIT、18场景严格同参考；额外WM_QUIT与SplitContainer继承差异保留。原Demo AOT显示/复选框/正常关闭通过，Windows两目标官方Drawing10.0.0保持。程序焦点不能替代物理Tab/鼠标验收；GTK4/AppKit原生焦点、资源及本机AOT均仍待实现/验证，XPL父项不关闭，见[028](batches/028.md)。

## 必须先解决的资源契约

`System.Drawing.Primitives` 的 Point/Size/Rectangle/Color 与 `System.Drawing.Common` 的 Font/Image/Icon/Bitmap/Graphics 不是同一个跨平台问题。现有公开 API、Designer 代码和资源直接使用后者；现代 .NET 的 System.Drawing.Common 是 Windows 专属。仅在内部改用 Cairo 或 CoreGraphics 不能使消费方 `new System.Drawing.Font(...)` 在 Linux/macOS 自动工作。

| ID | 状态 | 具体工作与通过条件 |
| --- | --- | --- |
| XPL-001 | 🔎 | 从真实 Designer 导出的 Font、Bitmap、Icon、ImageList、.resx 各取样例，列出公开类型身份/构造/转换/绘图依赖；不把普通字体图像全部划为 Windows 专属以压低分母 |
| XPL-002 | 🔎 | 查证能否保留这些类型的受支持跨平台实现；若只能更换类型/改源码，写清改动点和设计器往返影响，更新兼容承诺再进入完整后端，不能假装透明替换已解决 |
| XPL-003 | ⬜ | 验证同一静态 Designer 布局与资源在所选平台实际可用；至少中文文本、字体度量、位图、图标、缩放和释放；不引入全仓图形抽象或复制整个 Drawing 栈来跳过原型判断 |

## 原型排序

| 顺序/ID | 状态 | 内容 | 进入下一步的证据 |
| --- | --- | --- | --- |
| 1 XPL-010 | ⬜ | M0/M1 的线程、生命周期、布局契约稳定；冻结上述资源路线，确定首个真实用户平台 | 双目标基线可运行，资源选择有可编译/运行样例 |
| 2 XPL-011 | ⬜ | Linux 选择一套 GTK4 版本及发行版；先不同时兼容 GTK3/Qt；macOS 选择 AppKit，在真实 Mac 上开发 | 明确依赖版本、设备、CPU/RID、工具链 |
| 3 XPL-012 | ⬜ | Form/Button/Label/TextBox/ComboBox/ListBox、菜单/文件对话框、UI投递 | 同源业务操作可用；原生控件类型与事件轨迹记录 |
| 4 XPL-013 | ⬜ | 布局/滚动/DPI/中文IME/剪贴板/拖放/焦点/模态/辅助技术 | 本地交互验收，平台差异逐条入清单 |
| 5 XPL-014 | ⬜ | 各自系统构建 Native AOT；GTK系统依赖、应用打包；macOS .app、资源目录、签名/公证分发 | 干净机器安装、启动、操作、关闭；不得将 Windows 上交叉编译结果当已运行 |
| 6 XPL-015 | ⬜ | 按控件任务顺序扩展列表/树、容器、数据绑定、表格和高级控件 | 每控件三项独立 ≥98%，方法单列达标，未支持项公开 |

原型建议各限制为 2～3 个工程周，输出能否继续的结论；不将这段时间当作完整跨平台后端工期。首个平台选择有实际用户的平台，不同时招聘三套完整团队；若缺 Mac/桌面 Linux 环境，对应状态保持 🔎。

## 已知不能一一对应的范围

- HWND/Win32 Message/WndProc、Windows Shell/OLE/ActiveX 不跨平台等价；保留在 Windows 范围内，不能以随机原生指针冒充 HWND。
- Linux Wayland 的全局窗口定位、跨应用窗口控制与 Windows 不同；X11 特权能力不能代表全部 Linux。
- macOS 的应用级菜单、Command 快捷键、首响应者、模态 sheet 和全屏不能直接照抄 Windows 消息。可移植的事件/结果语义要对齐，平台差异要披露。
- AppKit 没有 WinForms MDI 的直接同等物；GTK4 也没有完整 MDI 子窗口框架。未证明可接受的原生组合前，不声称全量跨平台 MDI。
- WebBrowser 的 IE/COM DOM 与 WebKitGTK/WKWebView 不相同；能显示网页不代表 WebBrowser API 已兼容。
- 托盘在 Linux 桌面环境/协议之间不同；GTK4 没有 GtkStatusIcon，不能引用 GTK3 删除的控件作为已选 GTK4 实现。

官方依据：[System.Drawing.Common 平台限制](https://learn.microsoft.com/en-us/dotnet/core/compatibility/core-libraries/6.0/system-drawing-common-windows-only)、[Native AOT 互操作](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/interop)、[GTK4 文档](https://docs.gtk.org/gtk4/)、[Wayland](https://docs.gtk.org/gdk4/wayland.html)、[AppKit](https://developer.apple.com/documentation/appkit)、[NSApplication](https://developer.apple.com/documentation/appkit/nsapplication)。
