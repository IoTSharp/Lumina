using System.ComponentModel;
using System.Reflection;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

[Collection(ControlFocusCollection.Name)]
public sealed class M0ApplicationExitTests : IDisposable
{
    // Exercise the managed registration path without creating a real window.
    // The non-parallel collection isolates Application's process-wide state.
    private static readonly FieldInfo s_windowCreated = typeof(Application)
        .GetField("s_nativeWindowCreated", BindingFlags.Static | BindingFlags.NonPublic)!;
    private static readonly FieldInfo s_threadWindowCreated = typeof(Application)
        .GetField("t_nativeWindowCreated", BindingFlags.Static | BindingFlags.NonPublic)!;
    private readonly object? _windowCreated = s_windowCreated.GetValue(null);
    private readonly object? _threadWindowCreated = s_threadWindowCreated.GetValue(null);
    private readonly bool _autoInstall = WindowsFormsSynchronizationContext.AutoInstall;

    public M0ApplicationExitTests()
    {
        Assert.Empty(Application.OpenForms);
        WindowsFormsSynchronizationContext.AutoInstall = false;
    }

    public void Dispose()
    {
        WindowsFormsSynchronizationContext.AutoInstall = _autoInstall;
        s_windowCreated.SetValue(null, _windowCreated);
        s_threadWindowCreated.SetValue(null, _threadWindowCreated);
    }

    [Fact]
    public void Exit_NewFormCanCancelBeforeOlderQueriesAndExitCanBeRetried()
    {
        using var first = new HandlelessForm();
        using var second = new HandlelessForm();
        using var added = new HandlelessForm();
        var calls = new List<string>();
        var nested = new CancelEventArgs(true);
        bool cancel = true;
        first.FormClosing += (_, _) => calls.Add("first");
        second.FormClosing += (_, _) =>
        {
            calls.Add("second");
            Application.Exit(nested);
            if (cancel) { added.Register(); }
        };
        added.FormClosing += (_, e) =>
        {
            Assert.Equal(CloseReason.ApplicationExitCall, e.CloseReason);
            calls.Add("added");
            e.Cancel = cancel;
        };
        first.Register();
        second.Register();

        var result = new CancelEventArgs();
        Application.Exit(result);

        Assert.True(result.Cancel);
        Assert.False(nested.Cancel);
        Assert.Equal(["second", "added"], calls);
        Assert.Equal(3, Application.OpenForms.Count);

        calls.Clear();
        cancel = false;
        Application.Exit(result);

        Assert.False(result.Cancel);
        Assert.Equal(["added", "second", "first"], calls);
        Assert.Empty(Application.OpenForms);
    }

    [Fact]
    public void Exit_ClosesNewestFirstIncludingFormsAddedDuringFormClosed()
    {
        using var first = new HandlelessForm();
        using var second = new HandlelessForm();
        using var added = new HandlelessForm();
        var calls = new List<string>();
        first.FormClosing += (_, _) => calls.Add("query first");
        second.FormClosing += (_, _) => calls.Add("query second");
        added.FormClosing += (_, _) => calls.Add("query added");
        first.FormClosed += (_, _) => calls.Add("closed first");
        second.FormClosed += (_, e) =>
        {
            Assert.Equal(CloseReason.ApplicationExitCall, e.CloseReason);
            Assert.Same(first, Assert.Single(Application.OpenForms));
            calls.Add("closed second");
            added.Register();
        };
        added.FormClosed += (_, _) => calls.Add("closed added");
        first.Register();
        second.Register();

        Application.Exit();

        Assert.Equal(["query second", "query first", "closed second", "closed added", "closed first"], calls);
        Assert.True(added.IsDisposed);
        Assert.Empty(Application.OpenForms);
    }

    private sealed partial class HandlelessForm : Form
    {
        private static readonly FieldInfo s_showing = typeof(Form)
            .GetField("_showing", BindingFlags.Instance | BindingFlags.NonPublic)!;

        public void Register()
        {
            s_showing.SetValue(this, true);
            try { OnCreateControl(); }
            finally { s_showing.SetValue(this, false); }
        }
    }
}
