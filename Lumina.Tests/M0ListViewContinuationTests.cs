using System.Collections;
using System.Drawing;
using System.Runtime.InteropServices;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

public sealed class M0ListViewContinuationTests
{
    [Fact]
    public void SelectionState_IsSharedByTheManagedCollectionsBeforeHandleCreation()
    {
        using ListView list = new();
        ListViewItem first = list.Items.Add("first");
        first.Name = "first-key";
        ListViewItem second = list.Items.Add("second");

        first.Selected = true;

        Assert.True(first.Selected);
        Assert.Equal([0], list.SelectedIndices.ToArray());
        Assert.Same(first, Assert.Single(list.SelectedItems));
        Assert.True(list.SelectedItems.Contains(first));
        Assert.Equal(0, list.SelectedItems.IndexOf(first));
        Assert.Same(first, list.SelectedItems["first-key"]);
        Assert.Equal(0, list.SelectedItems.IndexOfKey("first-key"));

        Assert.Equal(2, list.SelectedIndices.Add(1));
        Assert.Equal([0, 1], list.SelectedIndices.ToArray());
        ((IList)list.SelectedIndices).Remove(0);
        Assert.False(first.Selected);
        Assert.True(second.Selected);

        list.SelectedItems.Clear();
        Assert.Empty(list.SelectedItems);
        Assert.Empty(list.SelectedIndices);
    }

    [Fact]
    public void NativeItemChanged_UpdatesManagedStateAndRaisesItemThenCollectionEvents()
    {
        using TestListView list = new();
        ListViewItem item = list.Items.Add("item");
        List<string> events = [];

        list.ItemSelectionChanged += (_, e) =>
            events.Add($"item:{e.ItemIndex}:{e.IsSelected}");
        list.SelectedIndexChanged += (_, _) => events.Add("selected");

        NativeListViewNotification notification = new()
        {
            iItem = 0,
            uOldState = 0,
            uNewState = 0x0002,
            uChanged = 0x0008,
        };

        nint pointer = Marshal.AllocHGlobal(Marshal.SizeOf<NativeListViewNotification>());
        try
        {
            Marshal.StructureToPtr(notification, pointer, false);
            Assert.True(list.RaiseNotify(-101, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        Assert.True(item.Selected);
        Assert.Equal(["item:0:True", "selected"], events);
        Assert.Equal([0], list.SelectedIndices.ToArray());

        notification.uOldState = 0x0002;
        notification.uNewState = 0;
        events.Clear();
        pointer = Marshal.AllocHGlobal(Marshal.SizeOf<NativeListViewNotification>());
        try
        {
            Marshal.StructureToPtr(notification, pointer, false);
            Assert.True(list.RaiseNotify(-101, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        Assert.False(item.Selected);
        Assert.Equal(["item:0:False", "selected"], events);
        Assert.Empty(list.SelectedItems);
    }

    [Fact]
    public void ImageCollectionReplacementAndRemovalStayManagedBeforeNativeHandleCreation()
    {
        using ImageList images = new();
        using Bitmap original = new(16, 16);
        using Bitmap replacement = new(16, 16);
        images.Images.Add("primary", original);

        images.Images[0] = replacement;

        Assert.Equal(-1, images.Images.IndexOf(original));
        Assert.Equal(0, images.Images.IndexOf(replacement));
        Assert.Equal("primary", images.Images.Keys[0]);

        images.Images.RemoveAt(0);
        Assert.Empty(images.Images);
    }

    [Fact]
    public void RemovingAnItemAndDisposingItsListViewReleaseCollectionOwnership()
    {
        ListViewGroup group = new("group");
        ListViewItem item;
        ColumnHeader column;

        using (ListView list = new())
        {
            list.Groups.Add(group);
            item = list.Items.Add("item");
            item.Group = group;
            column = list.Columns.Add("column");

            list.Items.Remove(item);

            Assert.Null(item.ListView);
            Assert.Null(item.Group);
            Assert.Empty(group.Items);
            Assert.Same(list, column.ListView);
        }

        Assert.Null(column.ListView);
        Assert.Null(group.ListView);
    }

    private sealed class TestListView : ListView
    {
        public bool RaiseNotify(int notificationCode, nint lParam)
            => OnNotify(notificationCode, lParam);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeListViewNotification
    {
        public NativeHeader hdr;
        public int iItem;
        public int iSubItem;
        public uint uNewState;
        public uint uOldState;
        public uint uChanged;
        public Point ptAction;
        public nint lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeHeader
    {
        public nint hwndFrom;
        public nuint idFrom;
        public uint code;
    }
}
