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
    private const int LVN_ITEMCHANGED = -101;

    private const int LVNI_FOCUSED = 0x0001;
    private const int LVNI_SELECTED = 0x0002;
    private const uint LVIF_STATE = 0x0008;
    private const uint LVIS_FOCUSED = 0x0001;
    private const uint LVIS_SELECTED = 0x0002;

    /// <inheritdoc />
    protected override bool OnNotify(int notificationCode, nint lParam)
    {
        if (notificationCode != LVN_ITEMCHANGED)
        {
            return base.OnNotify(notificationCode, lParam);
        }

        if (lParam == 0)
        {
            return true;
        }

        NMLISTVIEW notification = Marshal.PtrToStructure<NMLISTVIEW>(lParam);
        if ((notification.uChanged & LVIF_STATE) == 0
            || (uint)notification.iItem >= (uint)_items.Count)
        {
            return true;
        }

        bool oldSelected = (notification.uOldState & LVIS_SELECTED) != 0;
        bool newSelected = (notification.uNewState & LVIS_SELECTED) != 0;

        // Collection and handle synchronization can delete and reinsert native
        // rows. Their intermediate notifications are not user-visible changes.
        if (_synchronizingItems || _synchronizingColumns || _synchronizingGroups)
        {
            return true;
        }

        ListViewItem item = _items[notification.iItem];
        item.SetSelectedStateFromNative(newSelected);
        if (oldSelected == newSelected)
        {
            return true;
        }

        OnItemSelectionChanged(new ListViewItemSelectionChangedEventArgs(item, notification.iItem, newSelected));
        OnSelectedIndexChanged(EventArgs.Empty);
        return true;
    }

    /// <summary>Gets the items currently selected in the native list view.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SelectedListViewItemCollection SelectedItems => _selectedItems;

    /// <summary>Gets the zero-based indexes currently selected in the native list view.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public SelectedIndexCollection SelectedIndices => _selectedIndices;

    public event ListViewItemSelectionChangedEventHandler? ItemSelectionChanged;

    public event EventHandler? SelectedIndexChanged;

    protected virtual void OnItemSelectionChanged(ListViewItemSelectionChangedEventArgs e)
        => ItemSelectionChanged?.Invoke(this, e);

    protected virtual void OnSelectedIndexChanged(EventArgs e)
        => SelectedIndexChanged?.Invoke(this, e);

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
        if (NativeHandle == 0)
        {
            return;
        }

        Win32.LVITEMW item = new() { state = state, stateMask = stateMask };
        _ = Win32.SendMessageW(NativeHandle, LVM_SETITEMSTATE, index, ref item);
    }

    internal void SetItemSelected(ListViewItem item, bool selected)
    {
        if (!ReferenceEquals(item.ListView, this) || NativeHandle == 0)
        {
            return;
        }

        int index = _items.IndexOf(item);
        if (index >= 0)
        {
            SetNativeItemState(index, selected ? LVIS_SELECTED : 0, LVIS_SELECTED);
        }
    }

    private void ValidateItemIndex(int index)
    {
        if ((uint)index >= (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    /// <summary>Read-only selected item view backed by the native list view.</summary>
    [System.ComponentModel.ListBindable(false)]
    public sealed class SelectedListViewItemCollection : IList, IReadOnlyList<ListViewItem>
    {
        private readonly ListView _owner;

        public SelectedListViewItemCollection(ListView owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        }

        public bool IsReadOnly => true;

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

        public ListViewItem? this[string? key]
        {
            get
            {
                int index = IndexOfKey(key);
                return index >= 0 ? this[index] : null;
            }
        }

        public bool ContainsKey(string? key) => IndexOfKey(key) >= 0;

        public int IndexOf(ListViewItem? item)
        {
            if (item is null)
            {
                return -1;
            }

            int position = 0;
            foreach (int index in EnumerateIndexes())
            {
                if (ReferenceEquals(_owner._items[index], item))
                {
                    return position;
                }

                position++;
            }

            return -1;
        }

        public int IndexOfKey(string? key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return -1;
            }

            int position = 0;
            foreach (int index in EnumerateIndexes())
            {
                if (string.Equals(_owner._items[index].Name, key, StringComparison.InvariantCultureIgnoreCase))
                {
                    return position;
                }

                position++;
            }

            return -1;
        }

        public void Clear()
        {
            ListViewItem[] items = new ListViewItem[Count];
            int position = 0;
            foreach (ListViewItem item in this)
            {
                items[position++] = item;
            }

            foreach (ListViewItem item in items)
            {
                item.Selected = false;
            }
        }

        public void CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array);
            ListViewItem[] items = new ListViewItem[Count];
            int position = 0;
            foreach (ListViewItem item in this)
            {
                items[position++] = item;
            }

            Array.Copy(items, 0, array, index, items.Length);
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
                for (int index = 0; index < _owner._items.Count; index++)
                {
                    if (_owner._items[index].Selected)
                    {
                        indexes.Add(index);
                    }
                }

                return indexes;
            }

            int nativeIndex = -1;
            while ((nativeIndex = unchecked((int)Win32.SendMessageW(_owner.NativeHandle, LVM_GETNEXTITEM, nativeIndex, LVNI_SELECTED))) >= 0)
            {
                indexes.Add(nativeIndex);
                if (indexes.Count > _owner._items.Count)
                {
                    break;
                }
            }

            return indexes;
        }

        object? IList.this[int index]
        {
            get => this[index];
            set => throw new NotSupportedException();
        }

        bool IList.IsFixedSize => true;
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
        int IList.Add(object? value) => throw new NotSupportedException();
        void IList.Clear() => Clear();
        bool IList.Contains(object? value) => value is ListViewItem item && Contains(item);
        int IList.IndexOf(object? value) => value is ListViewItem item ? IndexOf(item) : -1;
        void IList.Insert(int index, object? value) => throw new NotSupportedException();
        void IList.Remove(object? value) => throw new NotSupportedException();
        void IList.RemoveAt(int index) => throw new NotSupportedException();
    }

    /// <summary>Read-only selected index view backed by the native list view.</summary>
    [System.ComponentModel.ListBindable(false)]
    public sealed class SelectedIndexCollection : IList, IReadOnlyList<int>
    {
        private readonly ListView _owner;

        public SelectedIndexCollection(ListView owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        }

        public bool IsReadOnly => false;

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
            return index >= 0 && index < _owner._items.Count && _owner._items[index].Selected;
        }

        public int IndexOf(int index)
        {
            int position = 0;
            foreach (int selectedIndex in EnumerateIndexes())
            {
                if (selectedIndex == index)
                {
                    return position;
                }

                position++;
            }

            return -1;
        }

        public int Add(int index)
        {
            _owner.ValidateItemIndex(index);
            _owner._items[index].Selected = true;
            return Count;
        }

        public void Clear()
        {
            int[] indexes = new int[Count];
            int position = 0;
            foreach (int index in this)
            {
                indexes[position++] = index;
            }

            foreach (int index in indexes)
            {
                _owner._items[index].Selected = false;
            }
        }

        public void Remove(int index)
        {
            _owner.ValidateItemIndex(index);
            _owner._items[index].Selected = false;
        }

        public void CopyTo(Array array, int index)
        {
            ArgumentNullException.ThrowIfNull(array);
            int[] indexes = [];
            List<int> values = EnumerateIndexes();
            indexes = values.ToArray();
            Array.Copy(indexes, 0, array, index, indexes.Length);
        }

        public IEnumerator<int> GetEnumerator() => EnumerateIndexes().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private List<int> EnumerateIndexes()
        {
            List<int> indexes = [];
            if (_owner.NativeHandle == 0)
            {
                for (int index = 0; index < _owner._items.Count; index++)
                {
                    if (_owner._items[index].Selected)
                    {
                        indexes.Add(index);
                    }
                }

                return indexes;
            }

            int nativeIndex = -1;
            while ((nativeIndex = unchecked((int)Win32.SendMessageW(_owner.NativeHandle, LVM_GETNEXTITEM, nativeIndex, LVNI_SELECTED))) >= 0)
            {
                indexes.Add(nativeIndex);
                if (indexes.Count > _owner._items.Count)
                {
                    break;
                }
            }

            return indexes;
        }

        object? IList.this[int index]
        {
            get => this[index];
            set => throw new NotSupportedException();
        }

        bool IList.IsFixedSize => false;
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
        int IList.Add(object? value)
        {
            if (value is not int index)
            {
                throw new ArgumentException("The value must be an item index.", nameof(value));
            }

            return Add(index);
        }
        void IList.Clear() => Clear();
        bool IList.Contains(object? value) => value is int index && Contains(index);
        int IList.IndexOf(object? value) => value is int index ? IndexOf(index) : -1;
        void IList.Insert(int index, object? value) => throw new NotSupportedException();
        void IList.Remove(object? value)
        {
            if (value is not int index)
            {
                throw new ArgumentException("The value must be an item index.", nameof(value));
            }

            Remove(index);
        }
        void IList.RemoveAt(int index) => throw new NotSupportedException();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NMLISTVIEW
    {
        public Win32.NMHDR hdr;
        public int iItem;
        public int iSubItem;
        public uint uNewState;
        public uint uOldState;
        public uint uChanged;
        public Win32.POINT ptAction;
        public nint lParam;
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

public delegate void ListViewItemSelectionChangedEventHandler(object? sender, ListViewItemSelectionChangedEventArgs e);

public class ListViewItemSelectionChangedEventArgs : EventArgs
{
    public ListViewItemSelectionChangedEventArgs(ListViewItem? item, int itemIndex, bool isSelected)
    {
        Item = item;
        ItemIndex = itemIndex;
        IsSelected = isSelected;
    }

    public ListViewItem? Item { get; }
    public int ItemIndex { get; }
    public bool IsSelected { get; }
}
