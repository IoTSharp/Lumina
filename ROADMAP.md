# LuminaForms 剩余路线图

更新：2026-12-24（Asia/Shanghai），以批次 069 后的文档交接和平台后端方法收口为基点。**用户已授权恢复 M0 公共基础、Application 和项目收敛实现；M1 及后续范围保持未授权。**

本页只保留尚未完成的工作与依赖。任务状态的唯一维护来源是[逐控件/公共任务页](docs/roadmap/README.md)，实施列与 [tasks.csv](docs/roadmap/tasks.csv)由现有工具生成。已完成的明确子范围在原任务页“已完成任务”中标记，交付历史统一见根目录 [CHANGELOG](CHANGELOG.md)，平台后端方法统一见[平台后端方法](docs/roadmap/platform-backend-method.md)。

## 风险优先顺序

本表把最可能导致返工的环境、资源、AOT 和平台依赖提前处理。`G0`、`G1`、`G2` 是验收闸门标签，不是新的任务 ID，不改变任务页状态，也不代表 M1 及后续范围已经获得编码授权。任务阶段标签仍由[逐控件与公共任务索引](docs/roadmap/README.md)维护，实际先后以阻塞依赖和真实样本优先级为准。

| 顺序 | 闸门/阶段 | 先解决的问题 | 进入与退出条件 | 任务入口 |
| --- | --- | --- | --- | --- |
| 0 | G0 环境、基线与项目收敛 | 真实 Windows AOT 主机/CI、固定 API 基线、项目引用和历史失败的可追踪性；解决当前 `Cross-OS native compilation is not supported` 的环境阻塞 | REP-001/003/004 的现状可复核；保留 064 FAIL、065 超时、UNKNOWN 和 NOT_RUN；不把环境失败归因于源码 | [REP-001/003/004](docs/roadmap/project-consolidation.md)、[验证门槛](docs/roadmap/validation.md) |
| 1 | M0 公共基础 | 线程、退出、句柄/窗口所有权、Application、列表集合/原生同步、资源构建和 AOT 警告 | 代码范围通过必要轻量检查；父项仍保留未完成边界；不以局部 PASS 清除历史全量失败 | [公共基础](docs/roadmap/foundations.md)、[Application](docs/roadmap/controls/Application.md)、[项目收敛](docs/roadmap/project-consolidation.md) |
| 2 | G1 Windows 出口闸门 | 真实窗口、Designer/resx、Font/Bitmap/Icon、中文、DPI、IME、输入、关闭释放和 Native AOT 交互 | 在真实 Windows 主机完成发布、启动、操作、资源消费和关闭；AOT/trim 警告逐项解释；Designer 往返有证据 | [验证门槛](docs/roadmap/validation.md)、[Control](docs/roadmap/controls/Control.md)、[Form](docs/roadmap/controls/Form.md) |
| 3 | M1 共享 WinForms 契约 | Control/Form/ApplicationContext、容器、布局、焦点、验证、输入和缩放 | 共享父项行为分别核查；不因继承链或同名类型自动关闭派生控件 | [基础与继承链](docs/roadmap/README.md#基础与继承链)、[依赖顺序](docs/roadmap/execution.md) |
| 4 | M2a 高频交互 | 文本、按钮、选择、日期、菜单、工具条、对话框和常用编辑行为 | 原生状态、托管对象、程序事件和用户事件有范围证据；重建和释放边界可回读 | [输入与显示](docs/roadmap/README.md#输入与显示)、[行为目录](docs/roadmap/behavior-catalog.md) |
| 5 | M2b 列表、树和集合 | ListView、TreeView、ImageList、分组、列/项、集合所属和原生同步 | 集合更新、选择、图像、重建、失败回滚和释放有证据；VirtualMode/OwnerDraw 单列缺口 | [列表与绑定](docs/roadmap/README.md#列表绑定与业务数据)、[ListView](docs/roadmap/controls/ListView.md)、[TreeView](docs/roadmap/controls/TreeView.md) |
| 6 | G2 真实应用迁移闸门 | 验证路线图是否真正减少业务迁移，而不是继续扩大同名类型数量 | 至少用监控、工业/设备、数据密集型三个样本记录源码改动、Designer/resx、第三方依赖、AOT、输入、DPI、启动和内存；该闸门是规划要求，不关闭任何任务 ID | [验证门槛](docs/roadmap/validation.md)、[项目收敛](docs/roadmap/project-consolidation.md) |
| 7 | XPL-001～003 资源与身份 | Linux Drawing 类型身份、传递依赖、资源 reader/converter、Font/Bitmap/Icon/ImageList 和真实资源运行 | 保留官方 Primitives 身份；在目标 Linux 上完成资源和中文/缩放/释放的实际运行；不能用同名 DLL 或 stub 代替 | [平台进入条件](docs/roadmap/platforms.md)、[项目需求](PROJECT_REQUIREMENTS.md) |
| 8 | XPL-010～014 有限原生原型 | GTK4 资源/窗口/五个高频控件、线程投递、输入、DPI、IME、辅助技术、Native AOT 和分发 | Linux 本机或目标设备可安装、启动、操作和关闭；平台差异逐条记录；macOS AppKit 单列原型 | [平台进入条件](docs/roadmap/platforms.md) |
| 9 | M3 数据与业务组件 | Binding/BindingSource/BindingContext、校验/错误、DataGridView 行列/样式/编辑和 BindingNavigator | 真实对象列表编辑、排序、虚拟模式、提交和 AOT 迁移均有范围证据；优先级由 G2 样本阻塞点调整 | [Binding](docs/roadmap/controls/Binding.md)、[DataGridView](docs/roadmap/controls/DataGridView.md)、[附属契约](docs/roadmap/contracts.md) |
| 10 | M4 高级和 Windows 专属契约 | PropertyGrid、派生绘制、可访问性、打印、OLE/拖放、MDI、浏览器和历史契约 | 逐成员披露平台差异；低频范围不能阻塞 G1、G2 或有限 XPL 原型；固定基线不缩减 | [全部任务](docs/roadmap/README.md)、[附属契约](docs/roadmap/contracts.md) |
| 11 | M5 按实证扩展平台 | Linux/macOS 列表、树、容器、绑定、表格和高级控件 | 只扩展已由真实样本证明有需求的范围；每个平台分别完成 Native AOT、资源消费、释放和逐控件验收 | [平台进入条件](docs/roadmap/platforms.md)、[依赖顺序](docs/roadmap/execution.md) |

详细依赖、验收边界和阶段跳过规则见[执行顺序](docs/roadmap/execution.md)。里程碑均未完成；当前没有控件具有完整逐项 98% 验收结论。

当前 M0 接续按以下顺序处理未完成范围。每一行仍使用原任务页和固定任务 ID，完成代码范围后才回写状态，不把局部回归视为完整控件或平台验收。

| 顺序 | 当前范围 | 主要任务入口 | 交付边界 |
| --- | --- | --- | --- |
| 1 | ApplicationContext 和 Application 宿主 | `ApplicationContext-04`、`FND-002`、Application 相关未完成行 | 无主窗、多窗口、取消关闭、外部宿主并发和异常/OLE 的确定范围 |
| 2 | ListView 原生选择和集合契约 | `ListView-04`、`ListView-05`、`FND-003` | 原生选择通知、选择集合同步、列/项集合所属和失败回滚的确定范围 |
| 3 | MaskedTextBox 输入和验证 | `MaskedTextBox-005`～`MaskedTextBox-008`、`FND-001` | 输入拒绝、插入模式、通知顺序、类型验证和 AOT 安全已知类型路径 |
| 4 | G1 Windows 出口闸门 | `REP-001`、`FND-004`、Control/Form 未完成边界 | 真实窗口、Designer/resx、输入、DPI、资源、关闭和 Native AOT 交互 |
| 5 | XPL 资源和原生后端原型 | `XPL-001`～`XPL-014` | 先冻结资源身份，再做 GTK4 和 AppKit 有限原生切片 |

## 验收与不可变约束

- [项目需求](PROJECT_REQUIREMENTS.md)规定 .NET 10、固定双目标 Demo、WinForms API/行为与 Drawing 平台策略；需求不充当实现或验收记录。
- Windows 使用官方 System.Drawing.Common；Linux 自有 Drawing 与 GTK4、macOS AppKit 均需独立资源/运行证据。平台原型不以重写全部 Drawing 为前提。
- [验证门槛](docs/roadmap/validation.md)集中记录最新已执行范围、未解失败和 NOT_RUN；[98% 口径](docs/roadmap/coverage.md)保持每控件、每平台和属性/事件/行为的独立分母。
- 固定 .NET 10.0.11 库存的 1,095 类型、61,240 成员记录及全部 2,204 任务 ID 保留。任务完成数量不是 API 支持率。

[文档导航](docs/index.md) · [变更与完成历史](CHANGELOG.md) · [当前交接](HANDOFF.md)
