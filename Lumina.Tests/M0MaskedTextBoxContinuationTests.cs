using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

[Collection(ControlFocusCollection.Name)]
public sealed class M0MaskedTextBoxContinuationTests
{
    [Fact]
    public void InsertKeyModeReportsOnlyEffectiveModeChanges()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox("00");
        var changes = new List<bool>();
        control.IsOverwriteModeChanged += (_, _) => changes.Add(control.IsOverwriteMode);

        Assert.False(control.IsOverwriteMode);
        Assert.False(control.PressKey(Keys.Insert));
        Assert.True(control.IsOverwriteMode);
        Assert.Equal([true], changes);

        Assert.False(control.PressKey(Keys.Insert));
        Assert.False(control.IsOverwriteMode);
        Assert.Equal([true, false], changes);

        control.InsertKeyMode = InsertKeyMode.Insert;
        Assert.Equal([true, false], changes);
        control.InsertKeyMode = InsertKeyMode.Overwrite;
        Assert.True(control.IsOverwriteMode);
        Assert.Equal([true, false, true], changes);
        control.InsertKeyMode = InsertKeyMode.Overwrite;
        Assert.Equal([true, false, true], changes);
        control.InsertKeyMode = InsertKeyMode.Default;
        Assert.False(control.IsOverwriteMode);
        Assert.Equal([true, false, true, false], changes);

        control.Mask = string.Empty;
        control.InsertKeyMode = InsertKeyMode.Overwrite;
        Assert.False(control.IsOverwriteMode);
        Assert.Equal([true, false, true, false], changes);
    }

    [Fact]
    public void ReadOnlyMaskedInputDoesNotConsumeKeyPressNotification()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox("0") { ReadOnly = true };

        Assert.False(control.PressCharacter('1'));
        Assert.Equal(string.Empty, control.Text);
    }

    [Fact]
    public void RejectionAndTextChangedNotificationsHaveStableOrderAndArguments()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox("00-00");
        var trace = new List<string>();
        var rejections = new List<(int Position, MaskedTextResultHint Hint)>();
        control.MaskInputRejected += (_, e) =>
        {
            trace.Add("reject");
            rejections.Add((e.Position, e.RejectionHint));
        };
        control.TextChanged += (_, _) => trace.Add("text");

        control.Text = "1x234";

        Assert.Equal("12-34", control.Text);
        Assert.Equal([(1, MaskedTextResultHint.DigitExpected)], rejections);
        Assert.Equal(["reject", "text"], trace);

        trace.Clear();
        rejections.Clear();
        control.RejectInputOnFirstFailure = true;
        control.Text = "9x";

        Assert.Equal("12-34", control.Text);
        Assert.Equal([(1, MaskedTextResultHint.DigitExpected)], rejections);
        Assert.Equal(["reject"], trace);
    }

    [Fact]
    public void ReentrantRejectionAndTextChangedHandlersDoNotCommitStaleCandidates()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox("00");
        bool rejectedReentered = false;
        control.MaskInputRejected += (_, _) =>
        {
            if (!rejectedReentered)
            {
                rejectedReentered = true;
                control.Text = "98";
            }
        };

        control.Text = "x1";
        Assert.Equal("98", control.Text);

        using var second = new HookMaskedTextBox("00");
        bool textReentered = false;
        second.TextChanged += (_, _) =>
        {
            if (!textReentered)
            {
                textReentered = true;
                second.Text = "77";
            }
        };

        second.Text = "12";
        Assert.Equal("77", second.Text);
    }

    [Fact]
    public void MaskChangedPrecedesTextChangedWhenMaskingExistingText()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox { Text = "12" };
        var trace = new List<string>();
        control.MaskChanged += (_, _) => trace.Add("mask");
        control.TextChanged += (_, _) => trace.Add("text");

        control.Mask = "00-00";

        Assert.Equal("12-", control.Text);
        Assert.Equal(["mask", "text"], trace);
    }

    [Fact]
    public void TypeValidationUsesKnownAotSafeConversionsAndRejectsCustomParsers()
    {
        using var scope = new ModelScope();
        using var control = new HookMaskedTextBox
        {
            FormatProvider = CultureInfo.InvariantCulture,
            Text = "1:02:03"
        };

        control.ValidatingType = typeof(TimeSpan);
        Assert.Equal(TimeSpan.Parse("1:02:03", CultureInfo.InvariantCulture), control.ValidateText());

        control.ValidatingType = typeof(DayOfWeek);
        control.Text = "Friday";
        Assert.Equal(DayOfWeek.Friday, control.ValidateText());

        control.ValidatingType = typeof(ReflectionTrap);
        control.Text = "value";
        TypeValidationEventArgs? result = null;
        control.TypeValidationCompleted += (_, e) => result = e;

        Assert.Null(control.ValidateText());
        Assert.NotNull(result);
        Assert.False(result!.IsValidInput);
        Assert.Contains("AOT-safe", result.Message);
    }

    [Fact]
    public void TypeValidationEventArgsPreservesTheNullableTypeContract()
    {
        var args = new TypeValidationEventArgs(null, false, null, "not validated");

        Assert.Null(args.ValidatingType);
        Assert.False(args.IsValidInput);
        Assert.Null(args.ReturnValue);
        Assert.Equal("not validated", args.Message);
    }

    private sealed class ReflectionTrap
    {
        public static object Parse(string value) => throw new InvalidOperationException(value);
    }

    private sealed class HookMaskedTextBox : MaskedTextBox
    {
        public HookMaskedTextBox() { }

        public HookMaskedTextBox(string mask) : base(mask) { }

        public bool PressCharacter(char character)
        {
            var args = new KeyPressEventArgs(character);
            OnKeyPress(args);
            return args.Handled;
        }

        public bool PressKey(Keys key)
        {
            var args = new KeyEventArgs(key);
            OnKeyDown(args);
            return args.Handled;
        }

        protected override Size DefaultSize => new(100, 20);
    }

    private sealed class ModelScope : IDisposable
    {
        private readonly bool _autoInstall = WindowsFormsSynchronizationContext.AutoInstall;

        public ModelScope() => WindowsFormsSynchronizationContext.AutoInstall = false;

        public void Dispose() => WindowsFormsSynchronizationContext.AutoInstall = _autoInstall;
    }
}
