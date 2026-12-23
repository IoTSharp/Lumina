---
title: "LuminaForms Quick Start"
permalink: /quickstart/
layout: default
---

# LuminaForms Quick Start

These examples target .NET 10 on Windows. See the [task index](roadmap/README.md) and [validation gates](roadmap/validation.md) for current compatibility and test results.

## Packages

For a single-target application, run the matching command in its project directory with a NuGet source that contains the packages.

| Application | Project settings | Command |
| --- | --- | --- |
| WinForms with optional window effects | `net10.0-windows`, `UseWindowsForms=true` | `dotnet add package Lumina.WinForms` |
| LuminaForms with Native AOT | `net10.0`, `PublishAot=true`, no WinForms reference | `dotnet add package Lumina.Forms` |

Both packages depend on `Lumina.Core`. The [dual-target demo](../NativeFormsDemo/NativeFormsDemo.csproj) already selects project references by target. It uses `Lumina.Ext.WinForms` (package ID `Lumina.WinForms`) for the Visual Studio designer and `Lumina.Forms` for Native AOT. Both Windows paths use Microsoft's `System.Drawing.Common`.

## WinForms

In an existing designer-backed form, call `SetMica` after `InitializeComponent`. The extension method lives in `System.Windows.Forms`. Use your form's existing class name and namespace.

```csharp
using System.Windows.Forms;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
        this.SetMica();
    }
}
```

## LuminaForms

Use this entry point in a `net10.0` Windows desktop application with `OutputType` set to `WinExe`.

```csharp
using System;
using Lumina.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ConfigureVisualStyles(settings =>
        {
            settings.ThemeMode = ThemeMode.System;
            settings.ApplyBackdropEffects = true;
            settings.PreferredVisualStyle = VisualStyleKind.System;
        });

        using var form = new Form { Text = "LuminaForms" };
        Application.Run(form);
    }
}
```

## LuminaForms Autoscaling

To use a custom form, replace `new Form` above with `new MainForm` and add this class in a separate file. Set the dimensions to the font metrics used at design time. The values below match the [demo designer](../NativeFormsDemo/frmMain.Designer.cs).

```csharp
using System.Drawing;
using Lumina.Forms;

public sealed class MainForm : Form
{
    public MainForm()
    {
        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
    }
}
```

## Theme Files

Copy [lumina-native-dark.json](../themes/nativeforms/lumina-native-dark.json) to `themes/nativeforms/` under the application's output and publish directories. Add these lines inside `Main` before creating the form. The palette overrides keep the other colors from the file.

```csharp
string path = System.IO.Path.Combine(
    AppContext.BaseDirectory, "themes", "nativeforms", "lumina-native-dark.json");
NativeTheme theme = NativeTheme.LoadJson(path);
theme.Palette.Accent = 0xFFFF7A00;
theme.Palette.FocusBorder = 0xFFFF7A00;
Application.UseTheme(theme);
```

To use the file unchanged, call `Application.LoadTheme(path)` after building the path.

## Analyzer Wiring

The `Lumina.Forms` NuGet package includes its .NET 10 analyzer under `analyzers/dotnet/cs`.

For project references, the demo sets `UseLuminaForms=true` only for `net10.0` and references the analyzer as a build tool.

```xml
<ItemGroup Condition="'$(UseLuminaForms)' == 'true'">
  <ProjectReference Include="..\Lumina.Forms.Analyzers\Lumina.Forms.Analyzers.csproj"
                    OutputItemType="Analyzer"
                    ReferenceOutputAssembly="false"
                    GlobalPropertiesToRemove="PublishAot;PublishTrimmed;PublishReadyToRun;PublishSingleFile;SelfContained;RuntimeIdentifier;RuntimeIdentifiers;PublishDir" />
</ItemGroup>
```

## Native AOT Publish

Run from the repository root on a Windows host with a .NET SDK that targets .NET 10 and the Windows x64 native build tools. [CI](../.github/workflows/ci.yml) uses a Windows runner with the .NET 10 SDK. Specifying `-r win-x64` selects the deployment target and still requires a Windows build host.

```powershell
dotnet publish NativeFormsDemo/NativeFormsDemo.csproj `
  -f net10.0 `
  -r win-x64 `
  -c Release `
  --self-contained true
```

The demo sets `PublishAot=true` for `net10.0`. A successful publish checks native compilation and linking. Launch, resource loading, interaction and shutdown require separate runtime checks.
