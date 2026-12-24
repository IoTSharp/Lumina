# LuminaForms 当前交接

更新：2026-12-24（Asia/Shanghai）。先读[项目需求](PROJECT_REQUIREMENTS.md)、[工作规则](AGENTS.md)和[任务索引](docs/roadmap/README.md)。

## 当前授权与归属

用户已授权按路线图开始 G0 和 M0：将路线图变更历史放到根目录 CHANGELOG，完成范围直接标记；多内部智能体并行实现 M0 公共基础、Application 和项目收敛；尽量少写测试，只做必要检查。Windows 真机验证在代码完成后集中执行，不恢复自动无限接续或监督自动化，后续暂停/停止优先。

当前主聊天继续使用 `D:\GitHub\Lumina` 的本地 main，不创建 worktree 或源码副本。当前由主智能体持有唯一编码、集成和 Git 归属，三个内部子智能体的分配范围已回读并停止写入。

新主按原任务的真实剩余依赖启动三个内部子智能体，先明确互不重叠的文件归属：MaskedTextBox真实模型/标准层级、列表集合与ImageList资源/原生同步、Application宿主/模态及异常/OLE缺口。主负责共用接口、资源/AOT告警、集成、文档与Git；不得重做已完成范围或扩大到M1。每个子智能体均须继承有界执行、工具发现、PID/父链归属和自有资源回收规则。

| 基点 | 当前状态 |
| --- | --- |
| 实施起点 | `313fa0fb685c2579919e2e3d7256ae2f3b3b7021`，main，开始时工作区干净 |
| 最新实现（已推送） | `e1775e0`，完成 M0 Application 宿主、ListView 选择/集合、MaskedTextBox 输入/验证限定范围和路线图方法收口；该提交已推送到 origin/main |
| 本次交接 | 本批已完成、提交并推送；后续继续按 M0 剩余依赖逐个任务推进，再进入 G1 Windows 出口闸门 |
| 工作区 | `D:\GitHub\Lumina` |
| 交付 | 按既有约定提交、推送并核对 HEAD / origin/main / 实际远端；最终 SHA 和回读写入本文件与 `docs/roadmap/validation.md` |

## 已交付实现

- 标准 ApplicationContext、Run 三重载、FormCollection/OpenForms、线程循环归属、取消退出预检、消息过滤及线程/应用退出通知。
- ShowDialog 两重载、Modal/FormClosed、嵌套消息泵、取消关闭、owner/窗口启用恢复、对话框复用与 WM_QUIT 向外传递；标准异常模式接线及线程资源清理。
- 标准 ButtonBase 及三个按钮类继承、既有原生 BUTTON/主题/默认标志迁移。
- ListView 项/列所属及真实 LVM 同步；Tree 节点/子树所属、循环拒绝、TVM 插入更新删除和 HTREEITEM 映射清理/失败回滚。
- Icon/Font 资源静态转换与解码，保留原始 Designer/resx；完整 Demo 的 CI win-x64 AOT 发布/产物上传，Core DWM Windows 入口与依赖清单。
- 所有控件任务页的日期/批次/提交历史归入根目录 CHANGELOG；任务页保留 ID 与完成状态，既有工具生成实施列与 tasks.csv。

## 本轮 G0/M0 已完成的限定范围

- `MaskedTextBox` 已直接继承 `TextBoxBase`，使用私有空掩码 provider 和真实 `MaskedTextProvider` 完成确定范围的构造、格式、选区、替换/插入/删除、拒绝、剪贴板和 AOT 安全已知类型验证。
- `ListView` 已补嵌套集合兼容入口、ImageList SafeHandle/键映射/重建与消费释放、ListViewGroup/GroupCollection 所属和 LVGROUP 原生同步；默认 View 为 LargeIcon。
- `Application` 已补外部宿主顶层窗口快照、模态期间动态窗口 scope、嵌套 scope 转移、宿主消息泵寿命边界和 ThreadExceptionDialog 默认路径。
- 资源构建链已补 NRBF 四字段 Font → LFR1 primitive 记录，生成的 AOT 组件容器分离匿名注册和名称契约；原始 Designer/resx 不改。
- 2026-12-24 继续按 M0 排雷顺序推进：`MaskedTextBox-003/004` 的显示、完成状态和提示符/密码确定范围已标 ✅；`ApplicationContext-04` 增加主窗 `FormClosed`/`HandleDestroyed` 一次性退出通知并保持 🟡；`ListView-04` 增加选择集合、焦点/顶部项、可见性、矩形和命中测试入口并保持 🟡。新增无窗口/未建句柄回归共 19/19 通过。
- 2026-12-24 M0 接续批次已完成三个互不重叠的限定范围：Application 补 UI 循环注册竞态和外部宿主退出清理；ListView 补 `LVN_ITEMCHANGED`、托管选择同步、无句柄选择集合、ImageList 替换/释放和所属清理；MaskedTextBox 补输入通知、InsertKeyMode、拒绝事件重入和已知类型 AOT 转换路径。新增回归和既有相关回归合并为 416/416 通过。

上述范围均为父任务内的部分代码完成，不能关闭完整控件、Application、资源/AOT 或平台验收任务。完整 OLE/COM 宿主、ImageStream/Designer streamer、通用 ApplyResources、VirtualMode/OwnerDraw、真实窗口/Designer/完整交互和 Linux/macOS 仍开放。

## 当前检查与剩余门槛

- PASS：最终 Release 方案及固定 Demo 双目标编译，0错误/1323警告；未隐藏警告，回执在 `artifacts/g0-m0-20261223-4dac/release.json`。
- PASS：新增退出、集合归属和句柄重建回归 8/8，Application/OLE、键盘队列、生命周期、同步上下文、集合和句柄相关回归 47/47；全量测试仍未重跑。
- PASS：WinForms、Lumina.Forms 和 Windows x64 Native AOT 资源探针均通过；NativeFormsDemo 与 Lumina.NotepadDemo 的 Windows x64 Native AOT 发布均通过，详细回执在 `artifacts/g0-m0-20261223-4dac`。
- PASS：固定基线和路线图校验均通过，包含 .NET 10.0.11、1095 类型、61240 成员、9047 接口成员、2204 任务 ID；保留 CRLF 的 `ListViewItem.cs` 通过 `core.whitespace=cr-at-eol` 检查，仓库默认 whitespace 检查的 CRLF 提示已单独记录。
- NOT_RUN：全量测试、Windows 真机/设计器/完整窗口交互、Linux/macOS 和本次 hosted CI 仍待执行。历史 064 FAIL、065 超时、UNKNOWN 和 NOT_RUN 均保留。
- PASS：本轮修复后 NativeFormsDemo 原生 AOT 产物生成且展开日志无 IL2026/IL2046/IL3050 警告；可见启动、输入、模态、关闭、Designer 往返与现场验收仍待。
- PASS：`dd09cf555c03ced014674d988a3540bcacc800bb` 已推送并由 `git ls-remote` 回读一致；本轮完整 `Lumina.slnx` Release 集成编译 0 错误，定向 M0 回归 19/19。该编译使用 `WarningLevel=0` 仅限制输出，既有警告基线仍按验证页保留。
- PASS：本批完整 `Lumina.slnx` Release 集成编译 0 错误、0 警告（使用 `WarningLevel=0` 控制输出）；ApplicationContext 宿主回归 26/26、ListView 新增 4/4、既有 ListView/ImageList 371/371 和合并 M0 定向回归 416/416 通过。真实窗口、Designer、Native AOT 运行、全量测试和 Linux/macOS 仍 NOT_RUN。
- PASS：`e1775e0` 已推送，推送回执为 `8e22d7a..e1775e0 main -> main`；后续交接文档收尾提交需再次核对 HEAD、origin/main 和实际远端 main。

M0 尚不能整体标为完成。剩余真实代码包括 MaskedTextBox 完整成员/IME/Designer、完整列表集合 API/ImageList/分组/样式、外部宿主 COM/OLE、通用 ApplyResources、VirtualMode/OwnerDraw，以及真实窗口、Designer、完整交互和 Linux/macOS 验收。各范围继续使用原任务 ID，完成基础类不关闭完整控件或父项。真机验收依用户要求集中后置，不由本轮编译、AOT 发布或定向回归推导 98%。

本轮编码后，下一排雷仍留在 M0 的未完成边界。优先顺序是 ApplicationContext 的无主窗/多窗口/取消关闭与宿主并发，ListView 的复选框/编辑/图像/分组和句柄重建契约，MaskedTextBox 的掩码边界/验证/IME，然后才进入 G1 Windows 真实窗口和 Designer/AOT 交互闸门。不得把 416/416 定向通过解释为真实窗口或 98% 兼容验收。

## 工作与资源

PowerShell仅7；外部命令用有界typed argv及Cordonix Job清理。初次缺还原资产、输出上限中止和资源首轮负例夹具错误均留回执；只将完整退出的实际结果计PASS。

未修改原始Designer/resx、固定API库存或历史批次档案。保留现有bin/obj、缓存及历史证据。资源探针临时脚本/fixture已回收，仅保留三份忽略证据；子智能体报告无持久进程或未提交内存文档。主调用回执均记录清理状态；不按进程名清理共享MCP/用户进程。

新主收到“开始接管”后，先核对本次交接HEAD/tracking/实际远端及工作区，确认接管并实际启动多个内部子智能体。旧主确认接管已发生后停止写入、归档；后续M0代码按现有授权继续，少测、真机后置、按实际完成状态更新并提交推送。除非用户再次明确要求，不再创建下一接续聊天，不恢复旧的无限批次或监督机制。
