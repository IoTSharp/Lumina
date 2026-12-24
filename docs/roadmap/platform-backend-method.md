# 平台后端方法与跨平台实现路线

更新：2026-12-24（Asia/Shanghai）。本文把对 [kojix2/libui-ng](https://github.com/kojix2/libui-ng) 的源码学习结果固化为 LuminaForms 的工程方法。libui-ng 只作为 C ABI、实现组织和验证体系的学习样本，Lumina 不链接、调用或依赖 libui-ng。本文是路线图和平台原型的参考文档，不代表 GTK4、AppKit、Linux Drawing 或 macOS 已经实现或验收。

## 文档定位

LuminaForms 继续以 WinForms 兼容为公共目标。libui-ng 提供的是一个值得学习的原生后端组织方式。Lumina 保留 `Lumina.Forms` 的类型名、继承关系、成员签名、默认值、事件顺序、布局、Designer/resx 和 `IDisposable` 语义。

参考范围集中在以下内容：

- 公共语义与平台实现分离
- 公共生命周期、父子关系和回调保护
- 每个平台使用系统原生窗口和控件
- UI 线程投递、定时器和退出清理
- CMake、CI、消费者工程和可重定位发布包
- 按平台分别记录差异、依赖、资源和 AOT 证据

以下内容不改变现有任务 ID、固定 API 分母、`NativeFormsDemo` 双目标或当前 M0 授权范围。

## 对 libui-ng 的准确理解

libui-ng 面向使用者提供 C API 和 C ABI。实现使用 C、Windows C++、Unix C 和 macOS Objective-C 的组合。根目录 [CMakeLists.txt](https://github.com/kojix2/libui-ng/blob/main/CMakeLists.txt) 先建立公共目标，再加入 `common`，最后按 `WIN32`、`APPLE` 或 `UNIX` 选择平台源码。

它的公共层包括控件生命周期、最小尺寸、图片表示、表格模型、矩阵、文本和回调保护。平台层分别实现原生控件、事件转换、消息循环和资源释放。Button 可以对照 [Windows](https://github.com/kojix2/libui-ng/blob/main/windows/button.cpp)、[Unix](https://github.com/kojix2/libui-ng/blob/main/unix/button.c) 和 [macOS](https://github.com/kojix2/libui-ng/blob/main/darwin/button.m) 三份实现。

libui-ng 当前 Unix 构建依赖 GTK3。Lumina 规划的是 GTK4，因此可以学习其结构、生命周期和事件边界，GTK3 控件源码需要按 GTK4 API 重新实现。

libui-ng 当前 `main` 仓库的 README 说明这是 kojix2 的非官方构建仓库，部分预构建分支可能被重写，ABI 变化也会在开发分支记录。参考或复制代码时使用不可变 release tag 或 commit，并保留 [MIT 许可证](https://github.com/kojix2/libui-ng/blob/main/LICENSE.md)要求的版权和许可声明。

## Lumina 的采用边界

| 领域 | 采用方式 | 约束 |
| --- | --- | --- |
| 公共 API | 继续使用 `Lumina.Forms` 和 WinForms 名称 | 不把 `uiControl`、`uiWindow` 或 libui-ng 的控件名称变成新的公共 API |
| libui-ng 运行依赖 | 不采用 | 不把 libui-ng 作为 NuGet、native library、子模块、运行时后端或发布资产 |
| 托管兼容核心 | 由 C# 保存属性、事件、集合、布局、模态、线程和释放语义 | 原生对象只同步托管状态，不取代托管对象的逻辑所有权 |
| 内部平台边界 | 可采用稳定的内部 C ABI 或 AOT 兼容的 `LibraryImport` | 不暴露 native struct 布局、随机指针或平台资源释放模型给 Demo 和业务代码 |
| Windows | 继续使用现有 Win32 和官方 `System.Drawing.Common` 路线 | 逐步抽取边界，不为模仿 libui-ng 而整体重写现有 Windows 实现 |
| Linux | 规划 GTK4、GLib、Cairo/Pango 和 `Lumina.Drawing.Common` | 先做有限真实原生场景，再决定扩展范围 |
| macOS | 规划 AppKit、CoreGraphics、CoreText 和独立原型 | 主线程、run loop、菜单、sheet modal 和首响应者分别验证 |
| 布局 | 保持 WinForms `Dock`、`Anchor`、`AutoSize`、表格和自动缩放语义 | libui-ng 的 Box、Form、Grid 只作为原生布局参考 |
| Drawing | 保留官方 Primitives 身份，按部署 OS/RID 选择提供者 | Drawing 提供者替换不能代替原生控件、事件和线程后端实现 |
| 构建发布 | 学习 CMake 的平台目标、消费者测试、SDK 和产物检查 | .NET 发布仍以 `net10.0`、RID、Native AOT 和现有项目收敛规则为准 |

## 目标架构

Lumina 的平台实现由本项目维护。Windows 尽可能使用现有 C# 与 Win32 互操作，Linux 使用 GTK4 及必要的内部 C ABI，macOS 使用 AppKit 及必要的内部 C ABI。libui-ng 的 `ui.h`、`common`、平台目录和 CMake 只用于学习接口边界、生命周期和工程组织，不进入 Lumina 的运行时调用链。

```text
WinForms 应用
Designer / resx
        |
Lumina.Forms 公共 API
        |
托管兼容核心
属性、事件、集合、布局、焦点、模态、Application、生命周期
        |
内部平台后端边界
        |
+----------------+----------------+----------------+
|                |                |
Windows          Linux            macOS
Win32            GTK4             AppKit
USER32           GLib             NSApplication
COMCTL32         Cairo / Pango    CoreGraphics / CoreText
```

### 托管兼容核心

托管层是 WinForms 行为的唯一来源，负责以下内容：

- 逻辑属性和默认值
- 事件参数、取消、重入和通知顺序
- 控件集合和父子所属
- `Control`、`Form`、`ApplicationContext` 和 `Application` 生命周期
- WinForms 布局和自动缩放
- UI 线程、`Invoke`、`BeginInvoke` 和异常归属
- Designer/resx、资源转换和 AOT 安全的已知类型路径
- `Dispose`、重建句柄和资源释放

### 内部平台边界

平台边界只提供内部操作类别：

- 初始化和关闭
- 顶层窗口和子控件创建
- 父子关系、显示、隐藏、启用和禁用
- Bounds、最小尺寸和重排通知
- 文本、字体、图像和图标同步
- 焦点、输入和事件回调
- UI 线程投递和定时器
- 原生销毁通知
- native 资源引用和释放

边界必须支持无句柄对象、句柄重建、父级切换、销毁中的回调和关闭时的队列清理。它不能让业务代码直接拥有 GTK、AppKit 或 Win32 资源。

### 原生后端

每个平台单独实现原生控件和系统事件。公共层只共享已经冻结的行为契约。平台后端必须返回真实失败，不能以空方法、伪句柄、吞异常或常量成功代替未实现能力。

## 三个平台的发布选择

| 发布场景 | 控件层 | 原生后端 | Drawing |
| --- | --- | --- | --- |
| `net10.0-windows` | `NativeFormsDemo` 使用真实 WinForms | Visual Studio Designer 和真实 WinForms | 官方 `System.Drawing.Common` |
| `net10.0` + `win-x64` 或 `win-arm64` | Lumina.Forms | Win32 | 官方 `System.Drawing.Common` |
| `net10.0` + Linux RID | Lumina.Forms | GTK4 | `Lumina.Drawing.Common`，身份和资产待 XPL-002 冻结 |
| `net10.0` + macOS RID | Lumina.Forms | AppKit | 按独立原型确定 |

`net10.0` 只表示目标框架。后端和 Drawing 提供者必须依据部署操作系统、RID 和明确的无 RID 策略选择，不能依据构建宿主操作系统或 TFM 单独判断。

## 生命周期和线程规则

libui-ng 的 [common/control.c](https://github.com/kojix2/libui-ng/blob/main/common/control.c) 和 [common/uipriv.h](https://github.com/kojix2/libui-ng/blob/main/common/uipriv.h) 是 Lumina 重点学习对象。Lumina 采用以下同类原则：

1. 托管 `Control` 是逻辑对象的所有者，原生对象是可重建的镜像。
2. 原生销毁必须通知托管层，通知处理不能访问已失效的 handle。
3. 用户回调期间的销毁请求可以排到安全的 UI 循环边界。
4. 父容器销毁、子控件销毁、显式 `Dispose` 和句柄重建必须各自只有一个最终释放路径。
5. 外部线程投递的回调在关闭后必须被拒绝或按已定义的清理路径结束。
6. 回调数据的释放函数最多执行一次，且释放线程和释放时机必须记录。
7. UI 线程、定时器、嵌套消息泵和 `WM_QUIT`、GLib 主上下文、AppKit run loop 的差异必须由平台后端吸收。

Lumina 的 `Application`、`ApplicationContext`、`WindowThreadDispatcher` 和 `WindowsFormsSynchronizationContext` 继续定义托管侧的公共语义。GTK4 和 AppKit 后端只实现投递机制和平台事件转换。

## 布局、资源和事件规则

- 原生布局系统不能直接替代 WinForms 布局语义。
- Designer 保存的静态布局继续由 `.Designer.cs` 和 `.resx` 管理。
- Font、Bitmap、Icon 和 ImageList 必须被目标平台原生控件真实消费。
- 图像像素格式、stride、alpha、字体度量、中文 fallback、流寿命和释放分别记录证据。
- GTK signal、AppKit target-action/delegate 和 Win32 消息统一转换到已有托管事件。
- 事件顺序、取消结果、重入、线程归属和异常归属按 WinForms 兼容要求测试。
- 无法一一映射的 HWND、Win32 消息、OLE、ActiveX、MDI、全局窗口坐标和托盘能力必须登记为平台差异。

## 构建、测试和发布方法

平台原型采用公共场景加平台场景的两层检查：

1. 公共托管模型检查属性、集合、事件、线程、生命周期和释放。
2. Windows、GTK4 和 AppKit 分别检查原生创建、消息/信号、焦点、输入、布局和销毁。
3. 每个平台分别执行 Native AOT 发布和实际启动、操作、资源消费、关闭。
4. 安装后消费者检查 native 依赖、资源目录、RID 资产和重新定位能力。
5. 真实窗口、Designer 往返、设备输入和平台 AOT 运行不能由编译、stub、无窗口探针或跨平台交叉编译代替。
6. 失败、超时、UNKNOWN 和 NOT_RUN 继续保留，局部 PASS 不覆盖历史全量失败。

libui-ng 的参考阅读顺序是 [README](https://github.com/kojix2/libui-ng/blob/main/README.md)、[ui.h](https://github.com/kojix2/libui-ng/blob/main/ui.h)、公共控制生命周期、三个 Button 实现、三个 `main` 实现和 [CI 工作流](https://github.com/kojix2/libui-ng/blob/main/.github/workflows/cmake.yml)。

## 与现有任务的关系

本文不创建新的任务 ID。现有任务按以下方式承接：

- `FND-001`～`FND-006` 继续关闭 WinForms 公共基础、Application、列表和资源阻塞。
- `REP-001`、`REP-003`、`REP-004` 继续负责环境、依赖和消费路径收敛。
- `XPL-001`～`XPL-003` 先冻结资源身份和真实资源运行条件。
- `XPL-010` 负责在线程、生命周期、布局和资源契约稳定后冻结首个内部平台边界。
- `XPL-011` 选择 GTK4 版本、Linux 发行版、AppKit 环境、CPU/RID 和 native 工具链。
- `XPL-012` 做 Form、Panel、Label、Button、TextBox、ComboBox、ListBox、菜单、文件对话框和 UI 投递的有限原生切片。
- `XPL-013` 做布局、滚动、DPI、中文 IME、剪贴板、焦点、模态、拖放和可访问性。
- `XPL-014` 做各自系统上的 Native AOT、依赖安装、应用打包和真实关闭释放。
- `XPL-015` 依据真实应用证据扩展列表、树、容器、绑定、表格和高级控件。

当前仍处于 M0。M1、完整 GTK4/AppKit 后端和平台扩面不会因为本文写入而自动获得编码授权。

## 明确不采用的方式

- 不链接、调用或依赖 libui-ng，不把它作为 Lumina 的运行时后端、native 资产或平台适配层。
- 不把 libui-ng 的 C API 变成 Lumina.Forms 公共 API。
- 不直接复制 GTK3 后端作为 GTK4 实现。
- 不用 libui-ng 的 Box、Form、Grid 语义替代 WinForms 布局。
- 不把 native handle 当作托管控件的唯一状态。
- 不为模仿 libui-ng 而整体重写当前 Windows 后端。
- 不把 Windows 编译、stub、无窗口资源探针或交叉编译结果记为 Linux/macOS 运行验收。
