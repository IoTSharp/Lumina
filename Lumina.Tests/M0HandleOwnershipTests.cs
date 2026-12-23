using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

[Collection(ControlFocusCollection.Name)]
public sealed class M0HandleOwnershipTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RecreatingDestinationPreservesMovedEditAndUndo(bool createdOnParkingWindow) => OnSta(() =>
    {
        using var source = new Form();
        using var destination = new RecreatingForm();
        using var edit = new TextBox { Text = "abcd" };
        _ = destination.Handle;
        if (!createdOnParkingWindow)
        {
            _ = source.Handle;
            edit.Parent = source;
        }

        nint handle = edit.Handle;
        edit.Parent = destination;
        Assert.Equal(destination.Handle, GetParent(handle));
        edit.Select(1, 2);
        _ = SendMessageW(handle, 0x00C2 /* EM_REPLACESEL */, -1, "X");
        Assert.Equal("aXd", edit.Text);
        Assert.True(edit.CanUndo);

        int changes = 0;
        int destroyed = 0;
        edit.TextChanged += (_, _) => changes++;
        edit.HandleDestroyed += (_, _) => destroyed++;
        destination.Rebuild();

        Assert.Equal(0, destroyed);
        Assert.Equal(handle, edit.Handle);
        Assert.Equal(destination.Handle, GetParent(handle));
        Assert.Equal(0, changes);
        Assert.True(edit.CanUndo);
        edit.Undo();
        Assert.Equal("abcd", edit.Text);
        Assert.Equal(1, changes);
    });

    [Fact]
    public void RecreatingReceiverRebuildsOnlyChildrenParkedBeforeDestruction() => OnSta(() =>
    {
        using var parent = new RecreatingForm();
        _ = parent.Handle;
        using var original = new TextBox { Parent = parent };
        using var late = new TextBox { Parent = parent };
        _ = original.Handle;
        int originalDestroyed = 0;
        int lateCreated = 0;
        original.HandleDestroyed += (_, _) => originalDestroyed++;
        late.HandleCreated += (_, _) => lateCreated++;
        parent.HandleCreated += (_, _) => { _ = late.Handle; };

        parent.Rebuild();

        Assert.Equal(1, originalDestroyed);
        Assert.Equal(1, lateCreated);
        Assert.Equal(parent.Handle, GetParent(original.Handle));
        Assert.Equal(parent.Handle, GetParent(late.Handle));
    });

    private sealed partial class RecreatingForm : Form
    {
        internal void Rebuild() => RecreateHandle();
    }

    private static void OnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            WindowsFormsSynchronizationContext.AutoInstall = false;
            try { action(); }
            catch (Exception error) { failure = error; }
            finally
            {
                try
                {
                    Application.ExitThread();
                    typeof(Application).GetMethod("DisposeThemedCommonControlsActivation",
                        BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
                }
                catch (Exception error)
                {
                    failure = failure is null ? error : new AggregateException(failure, error);
                }
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(12)), "Handle ownership test timed out.");
        if (failure is not null) { ExceptionDispatchInfo.Capture(failure).Throw(); }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetParent(nint hwnd);

    [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern nint SendMessageW(nint hwnd, int message, nint wParam, string lParam);
}
