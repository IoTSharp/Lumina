# 剩余工作依赖与验收顺序

更新：2026-12-23，用户已授权恢复 M0 实现。本页按风险优先顺序安排环境、基础、Windows 出口、真实应用和平台原型；M1 及后续仍以[HANDOFF](../../HANDOFF.md)授权为准。

状态只在[控件与公共任务页](README.md)维护；本页不重复完成子项或每批测试总述。已完成范围在各任务页直接标记，变更统一见根目录 [CHANGELOG](../../CHANGELOG.md)，详细证据见[批次历史](batches/README.md)；失败和未运行门槛见[验证](validation.md)。

本页的 `G0`、`G1`、`G2` 只是风险和验收闸门标签，不新增任务 ID，不改变任务状态，也不为 M1 及后续范围授予编码授权。`docs/roadmap/README.md` 中的阶段标签用于任务归属，不能单独决定全局先后。跨阶段拆分的对象可以在其真实阻塞依赖满足后提前处理，但必须保留进入条件、退出证据和未完成边界。

平台后端实现方法统一遵循[平台后端方法](platform-backend-method.md)。M0 先稳定托管兼容核心、线程、生命周期、集合、资源和 AOT 契约，再冻结内部平台边界。后端实现按一个明确任务一个受限范围推进，原生对象作为托管状态的镜像，公共 WinForms API 不随平台原型改变。

## 排雷顺序

路线图先处理会造成大面积返工的风险，再扩展控件数量。当前顺序如下：

1. `G0` 环境、固定基线和项目收敛，优先处理 `REP-001/003/004`、真实 Windows AOT 主机/CI 和历史失败可追踪性。
2. `M0` 线程、退出、窗口所有权、Application、列表同步、资源构建和 AOT 警告闭环。
   当前接续顺序是 ApplicationContext 的无主窗/多窗口/取消关闭与宿主并发，ListView 的原生选择通知和剩余集合契约，MaskedTextBox 的输入通知和类型验证。每个范围完成后分别回写任务页、验证记录和 CHANGELOG。
3. `G1` Windows 出口闸门，完成真实窗口、Designer/resx、资源、中文、DPI、IME、输入、释放和 Native AOT 交互。
4. `M1` Control、Form、ApplicationContext、容器、布局、焦点、验证、输入和缩放等共享契约。
5. `M2a` 高频输入、编辑、选择、菜单、工具条和对话框。
6. `M2b` ListView、TreeView、ImageList、分组、列/项、集合和原生同步。
7. `G2` 监控、工业/设备、数据密集型三个真实应用迁移样本，记录改动量和实际阻塞点。该闸门不关闭任务 ID。
8. `XPL-001～003` 资源身份、传递依赖和 Linux 实际资源运行，先验证 Drawing 闭环。
9. `XPL-010～014` GTK4 有限原生原型、线程/输入/DPI/辅助技术、Linux AOT 和分发，macOS AppKit 独立记录。
10. `M3` Binding、校验、DataGridView 和业务组件，优先处理 G2 样本已证明的阻塞点。
11. `M4` 高级绘制、打印、OLE/拖放、MDI、浏览器和历史契约。
12. `M5` 按真实应用证据扩展 Linux/macOS，不按控件数量或平台数量自动扩面。

这个顺序把 XPL 原型从 M4 之后前移。OLE、打印、浏览器和历史契约不能阻塞 Linux 资源与 GTK4 可行性判断，也不能取代 Windows 出口闸门。

## 当前最接近的剩余依赖

| 依赖链 | 原任务范围 | 下一步需解决的问题 | 保持开放的边界 |
| --- | --- | --- | --- |
| UI 线程/循环归属 → 退出与模态 | FND-002；Application-01/03/04/06/12；Form-07；同步上下文父项 | 标准Context/循环归属/模态/过滤代码已接；本轮补同线程外部宿主窗口快照、模态新增窗口scope和宿主泵寿命边界；仍需极端退出/并发与历史WM_QUIT差分 | 064 全量 FAIL 与 065 超时原因未定；本轮代码修复和必要轻量回归不清除历史全量失败 |
| 原生通知来源 → 接收者寿命 | FND-011；Control-17；TextBoxBase-006；Form-16 | 原反射父 Form 销毁/重建关系、其他通知结果语义和完整派生恢复 | 069 的结果 0/1 回传不等于完整反射或任意高位返回值验证 |
| RichEdit 文本/游标 → 余下通知与编辑 | RichTextBox-002/005/006/007/008/009/010/011 | LinkClicked/完整 TextChanged 与通知顺序；文件重载/StreamType/编码/锁；Undo/Redo/动作名/OLE；Find、选择方向与测量 | ambient/主题、字符段落交互、RTL/缩放/DPI、辅助技术仍待 |
| TextBoxBase → MaskedTextProvider → 掩码输入/验证 | MaskedTextBox-001～011；FND-001；TextBoxBase 未完父项 | 直接层级、构造与真实模型，继而文本/选区、输入拒绝、覆盖模式、文化和类型验证 | 不能以存值属性、基类完成或 RichEdit 进展代替真实掩码模型 |
| 共享输入/布局 → 派生控件逐项闭环 | FND-010～021/023/026；各控件父项 | 真正剪贴板/菜单/物理输入、正向可见点击、派生布局、AutoScale/跨屏 DPI 与 Designer | 不用 DefaultCursor/ToString 或元数据全集阻塞已确定的真实行为依赖；这些缺口仍登记 |

这里没有创建新任务或改变优先级。每个具体缺口继续使用原任务 ID，已完成子范围不重复分配。

2026-11-11 接续代码状态：MaskedTextBox 真实模型、ListView/ImageList/Group 确定范围和 Application 外部宿主/异常对话框确定范围已落地；父项仍保持开放，下一步依赖是完整成员/通知/Designer/AOT/真机检查。

## 全局顺序

| 顺序 | 阶段 | 剩余交付 | 进入/退出条件 |
| --- | --- | --- | --- |
| 0 | G0 | 环境、固定基线、项目收敛和历史结果回读 | `REP-001/003/004` 现状可复核；真实 Windows AOT 主机/CI 有执行路径；保留 064 FAIL、065 超时、UNKNOWN 和 NOT_RUN |
| 1 | M0 | 线程/生命周期阻塞，列表所属/原生同步，主窗/资源/AOT 与告警 | [FND-001～006](foundations.md)、[REP-001/003/004](project-consolidation.md)按实际依赖闭环；记录历史差异和测试失败 |
| 2 | G1 | Windows 真实窗口、Designer/resx、资源、输入、DPI/IME、释放和 Native AOT 交互 | 真实 Windows 主机完成发布、启动、操作、资源消费和关闭；警告逐项解释；不以编译或局部回归代替 |
| 3 | M1 | Control/容器/Form、ApplicationContext、布局/焦点/验证/输入/DPI | 基础与各派生类分别核查，不由继承自动获得完成状态 |
| 4 | M2a | 高频输入、编辑、选择、菜单、工具条、公共对话框和 NotifyIcon/TaskDialog | 原生状态与托管对象一致，程序与用户事件、重建/释放均有范围证据 |
| 5 | M2b | ListView/TreeView、列表/树集合、ImageList、分组、列/项和原生同步 | 嵌套布局、集合/Owner、取消/快捷键、选择、图像、失败回滚和关闭语义有证据 |
| 6 | G2 | 监控、工业/设备、数据密集型三个真实应用迁移样本 | 记录源码/Designer/resx 改动、第三方依赖、AOT、输入、DPI、启动、内存和阻塞点；不关闭任务 ID |
| 7 | XPL-001～003 | 资源/依赖身份和 Linux 实际资源运行 | 保留官方 Primitives 身份；目标 Linux 真实消费 Font/Bitmap/Icon/ImageList，完成中文、缩放和释放证据 |
| 8 | XPL-010～014 | Linux GTK4 有限原生原型、线程/输入/DPI/辅助技术、Native AOT 和分发；macOS AppKit 独立原型 | 按[项目需求](../../PROJECT_REQUIREMENTS.md)与[XPL 闸门](platforms.md)；不必先完成全部历史 Windows 控件或重写全部 Drawing |
| 9 | M3 | Binding/BindingSource/BindingContext → 校验/错误 → DataGridView 行列/样式/编辑 → BindingNavigator；常用缺项 | 真实对象列表编辑、排序/虚拟模式、Clone/共享行/提交和 AOT 迁移；优先级由 G2 样本调整 |
| 10 | M4 | PropertyGrid、Printing、派生绘制/UIA、OLE/拖放、WebBrowser/MDI、历史契约 | 历史项先匹配固定 .NET 10 异常契约；恢复旧版 UI 属可选扩展，不稀释活跃控件分母 |
| 11 | M5 | 按相同业务依赖扩展 Linux/macOS | 各平台实际 Native AOT 运行、原生资源消费、释放与逐控件兼容验收 |

P0 是当前阶段的前置阻塞，P1 是共同基础和高频场景，P2 是业务/高级能力，P3 是低频/历史补齐。同一阶段先解决共享依赖，再按控件内优先级执行；M4 页内的 P0 不越过 M0。任务数量与固定 API 分母分别统计。

## 完成与检查规则

明确范围实现并通过必要编译/轻量检查后才可标 ✅ 代码完成；父项仍有工作就保持 🟡/🚧。平台、设计器、AOT 实际运行、设备和完整兼容验收分别记录，🧪 只用于匹配其平台与范围的可复现证据。[完整 Control 专项](controls/Control.md)既定的 Windows/AOT/相关 Designer 验收仍是其完成条件。

当前M0实施只更新对应任务状态和根目录CHANGELOG，使用 `tools/compatibility/Validate-Roadmap.ps1 -ExportTasks` 生成索引实施列及 tasks.csv，再普通校验。实际命令/首失败/诊断保存在现有artifacts，当前未解门槛写validation，HANDOFF只写当前归属与接续范围；入口页不逐批复制相同摘要。

本轮只运行必要编译、少量与实现风险直接相关的轻量回归，以及文档链接/任务导出检查；全量、设备、设计器和实际AOT交互集中后置。文档检查PASS不能清除现有产品失败。
