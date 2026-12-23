using System.Drawing;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

public sealed class ListViewSelectionTests
{
    [Fact]
    public void SelectionViews_StayEmptyBeforeNativeHandleCreation()
    {
        using ListView list = new();
        list.Items.Add("first");

        Assert.Same(list.SelectedItems, list.SelectedItems);
        Assert.Same(list.SelectedIndices, list.SelectedIndices);
        Assert.Empty(list.SelectedItems);
        Assert.Empty(list.SelectedIndices);
        Assert.Null(list.FocusedItem);
        Assert.Null(list.TopItem);
        Assert.False(list.IsHandleCreated);
    }

    [Fact]
    public void HitTestAndItemBounds_UseSafeNoHandleResults()
    {
        using ListView list = new();
        list.Items.Add("first");

        ListViewHitTestInfo hit = list.HitTest(new Point(4, 5));

        Assert.Null(hit.Item);
        Assert.Null(hit.SubItem);
        Assert.Equal(ListViewHitTestLocations.None, hit.Location);
        Assert.Null(list.GetItemAt(4, 5));
        Assert.Equal(Rectangle.Empty, list.GetItemRect(0));
        Assert.False(list.IsHandleCreated);
    }

    [Fact]
    public void EnsureVisible_ValidatesManagedIndexWithoutMaterializingHandle()
    {
        using ListView list = new();
        list.Items.Add("first");

        list.EnsureVisible(0);

        Assert.Throws<ArgumentOutOfRangeException>(() => list.EnsureVisible(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => list.EnsureVisible(1));
        Assert.False(list.IsHandleCreated);
    }

    [Fact]
    public void FocusedItem_RejectsAnItemOwnedByAnotherListView()
    {
        using ListView first = new();
        using ListView second = new();
        ListViewItem item = first.Items.Add("first");

        Assert.Throws<ArgumentException>(() => second.FocusedItem = item);
        Assert.False(first.IsHandleCreated);
        Assert.False(second.IsHandleCreated);
    }
}
