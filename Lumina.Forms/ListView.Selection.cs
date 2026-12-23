using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Lumina.Forms;

public partial class ListView
{
    private const int LVM_GETNEXTITEM = Win32.LVM_FIRST + 12;
    private const int LVM_GETITEMRECT = Win32.LVM_FIRST + 14;
    private const int LVM_HITTEST = Win32.LVM_FIRST + 18;
    private const int LVM_ENSUREVISIBLE = Win32.LVM_FIRST + 19;
    private const int LVM_GETTOPINDEX = Win32.LVM_FIRST + 39;
    private const int LVM_SETITEMSTATE = Win32.LVM_FIRST + 43;

    private const int LVNI_FOCUSED = 0x0001;
    private const int LVNI_SELECTED = 0x0002;
    private const uint LVIS_FOCUSED = 0x0001;

    /// <summary>Gets the items currently selected in the native list view.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SelectedListViewItemCollection SelectedItems => _selectedItems;

    /// <summary>Gets the zero-based indexes currently selected in the native list view.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SelectedIndexCollection SelectedIndices => _selectedIndices;

    /// <summary>Gets or sets the item that currently owns the native focus rectangle.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ListViewItem? FocusedItem
    {
        get
        {
            int index = GetNativeItemIndex(LVNI_FOCUSED);
            return index >= 0 && index < _items.Count ? _items[index] : null;
        }
        set
        {
            if (value is not null && !ReferenceEquals(value.ListView, this))
            {
                throw new ArgumentException("The item belongs to a different ListView.", nameof(value));
            }

            if (NativeHandle == 0)
            {
                return;
            }

            if (value is null)
            {
                SetNativeItemState(-1, 0, LVIS_FOCUSED);
                return;
            }

            int index = _items.IndexOf(value);
            if (index < 0)
            {
                throw new ArgumentException("The item does not belong to this ListView.", nameof(value));
            }

            SetNativeItemState(index, LVIS_FOCUSED, LVIS_FOCUSED);
        }
    }

    /// <summary>Gets or sets the first item currently visible in the native list view.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ListViewItem? TopItem
    {
        get
        {
            if (NativeHandle == 0)
            {
                return null;
            }

            int index = unchecked((int)Win32.SendMessageW(NativeHandle, LVM_GETTOPINDEX, 0, 0));
            return index >= 0 && index < _items.Count ? _items[index] : null;
        }
        set
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (!ReferenceEquals(value.ListView, this))
            {
                throw new ArgumentException("The item belongs to a different ListView.", nameof(value));
            }

            EnsureVisible(value.Index);
        }
    }

    /// <summary>Scrolls the specified item into the visible portion of the control.</summary>
    public void EnsureVisible(int index)
    {
        ValidateItemIndex(index);
        if (NativeHandle != 0)
        {
            _ = Win32.SendMessageW(NativeHandle, LVM_ENSUREVISIBLE, index, 1);
        }
    }

    /// <summary>Gets the item at the specified client coordinate.</summary>
    public ListViewItem? GetItemAt(int x, int y) => HitTest(x, y).Item;

    /// <summary>Gets the bounds of an item using its full native bounds.</summary>
    public Rectangle GetItemRect(int index) => GetItemRect(index, ItemBoundsPortion.Entire);

    /// <summary>Gets a requested portion of an item's native bounds.</summary>
    public Rectangle GetItemRect(int index, ItemBoundsPortion portion)
    {
        ValidateItemIndex(index);
        if ((uint)portion > (uint)ItemBoundsPortion.ItemOnly)
        {
            throw new InvalidEnumArgumentException(nameof(portion), (int)portion, typeof(ItemBoundsPortion));
        }

        if (NativeHandle == 0)
        {
            return Rectangle.Empty;
        }

        Win32.RECT native = new() { Left = (int)portion };
        if (Win32.SendMessageW(NativeHandle, LVM_GETITEMRECT, index, ref native) == 0)
        {
            return Rectangle.Empty;
        }

        return Rectangle.FromLTRB(native.Left, native.Top, native.Right, native.Bottom);
    }

    /// <summary>Returns the native hit-test result at the specified client coordinate.</summary>
    public ListViewHitTestInfo HitTest(Point point) => HitTest(point.X, point.Y);

    /// <summary>Returns the native hit-test result at the specified client coordinate.</summary>
    public ListViewHitTestInfo HitTest(int x, int y)
    {
        if (NativeHandle == 0)
        {
            return new ListViewHitTestInfo(null, null, ListViewHitTestLocations.None);
        }

        Win32.LVHITTESTINFO native = new() { pt = new Win32.POINT { x = x, y = y } };
        int index = unchecked((int)Win32.SendMessageW(NativeHandle, LVM_HITTEST, 0, ref native));
        ListViewItem? item = index >= 0 && index < _items.Count ? _items[index] : null;
        ListViewItem.ListViewSubItem? subItem = null;
        if (item is not null && native.iSubItem >= 0 && native.iSubItem < item.SubItems.Count)
        {
            subItem = item.SubItems[native.iSubItem];
        }

        return new ListViewHitTestInfo(item, subItem, (ListViewHitTestLocations)native.flags);
    }

    private int GetNativeItemIndex(int relation)
    {
        if (NativeHandle == 0)
        {
            return -1;
        }

        return unchecked((int)Win32.SendMessageW(NativeHandle, LVM_GETNEXTITEM, -1, relation));
    }

    private void SetNativeItemState(int index, uint state, uint stateMask)
    {
        Win32.LVITEMW item = new() { state = state, stateMask = stateMask };
        _ = Win32.SendMessageW(NativeHandle, LVM_SETITEMSTATE, index, ref item);
    }

    private void ValidateItemIndex(int index)
    {
        if ((uint)index >= (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    /// <summary>Read-only selected item view backed by the native list view.</summary>
    public sealed class SelectedListViewItemCollection : IReadOnlyList<ListViewItem>
    {
        private readonly ListView _owner;

        internal SelectedListViewItemCollection(ListView owner) => _owner = owner;

        public int Count => EnumerateIndexes().Count;

        public ListViewItem this[int index]
        {
            get
            {
                List<int> indexes = EnumerateIndexes();
                if ((uint)index >= (uint)indexes.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return _owner._items[indexes[index]];
            }
        }

        public bool Contains(ListViewItem? item)
        {
            if (item is null)
            {
                return false;
            }

            foreach (int index in EnumerateIndexes())
            {
                if (ReferenceEquals(_owner._items[index], item))
                {
                    return true;
                }
            }

            return false;
        }

        public IEnumerator<ListViewItem> GetEnumerator()
        {
            foreach (int index in EnumerateIndexes())
            {
                yield return _owner._items[index];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private List<int> EnumerateIndexes()
        {
            List<int> indexes = [];
            if (_owner.NativeHandle == 0)
            {
                return indexes;
            }

            int index = -1;
            while ((index = unchecked((int)Win32.SendMessageW(_owner.NativeHandle, LVM_GETNEXTITEM, index, LVNI_SELECTED))) >= 0)
            {
                indexes.Add(index);
                if (indexes.Count > _owner._items.Count)
                {
                    break;
                }
            }

            return indexes;
        }
    }

    /// <summary>Read-only selected index view backed by the native list view.</summary>
    public sealed class SelectedIndexCollection : IReadOnlyList<int>
    {
        private readonly ListView _owner;

        internal SelectedIndexCollection(ListView owner) => _owner = owner;

        public int Count => EnumerateIndexes().Count;

        public int this[int index]
        {
            get
            {
                List<int> indexes = EnumerateIndexes();
                if ((uint)index >= (uint)indexes.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                return indexes[index];
            }
        }

        public bool Contains(int index)
        {
            foreach (int selectedIndex in EnumerateIndexes())
            {
                if (selectedIndex == index)
                {
                    return true;
                }
            }

            return false;
        }

        public IEnumerator<int> GetEnumerator() => EnumerateIndexes().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private List<int> EnumerateIndexes()
        {
            List<int> indexes = [];
            if (_owner.NativeHandle == 0)
            {
                return indexes;
            }

            int index = -1;
            while ((index = unchecked((int)Win32.SendMessageW(_owner.NativeHandle, LVM_GETNEXTITEM, index, LVNI_SELECTED))) >= 0)
            {
                indexes.Add(index);
                if (indexes.Count > _owner._items.Count)
                {
                    break;
                }
            }

            return indexes;
        }
    }
}

/// <summary>Identifies the part of a list-view item hit by a coordinate.</summary>
[Flags]
public enum ListViewHitTestLocations
{
    None = 0x0001,
    Image = 0x0002,
    Label = 0x0004,
    StateImage = 0x0008,
    AboveClientArea = 0x0008,
    BelowClientArea = 0x0010,
    LeftOfClientArea = 0x0020,
    RightOfClientArea = 0x0040,
}

/// <summary>Represents a list-view hit-test result.</summary>
public sealed class ListViewHitTestInfo
{
    public ListViewHitTestInfo(ListViewItem? item, ListViewItem.ListViewSubItem? subItem, ListViewHitTestLocations location)
    {
        Item = item;
        SubItem = subItem;
        Location = location;
    }

    public ListViewItem? Item { get; }
    public ListViewItem.ListViewSubItem? SubItem { get; }
    public ListViewHitTestLocations Location { get; }
}

/// <summary>Specifies which portion of a list-view item should be returned.</summary>
public enum ItemBoundsPortion
{
    Entire = 0,
    Icon = 1,
    Label = 2,
    ItemOnly = 3,
}

internal static partial class Win32
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct LVHITTESTINFO
    {
        public POINT pt;
        public uint flags;
        public int iItem;
        public int iSubItem;
        public int iGroup;
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    internal static extern nint SendMessageW(nint hWnd, int msg, nint wParam, ref LVHITTESTINFO lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    internal static extern nint SendMessageW(nint hWnd, int msg, nint wParam, ref LVITEMW lParam);
}
