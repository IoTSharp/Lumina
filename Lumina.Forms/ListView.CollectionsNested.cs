namespace Lumina.Forms;

public partial class ListView
{
    // Public collection constructors create additional views over the same
    // data read by Items, Columns and the native synchronization routines.
    private readonly List<ListViewItem> _itemData = [];
    private readonly List<ColumnHeader> _columnData = [];

    /// <summary>Standard nested collection identity retained alongside the historical top-level alias.</summary>
    public class ListViewItemCollection : global::Lumina.Forms.ListViewItemCollection
    {
        public ListViewItemCollection(ListView owner) : base(owner, owner?._itemData ?? []) { }
        internal ListViewItemCollection(ListViewGroup owner) : base(owner) { }
        public new System.Collections.IEnumerator GetEnumerator() => base.GetEnumerator();
    }

    public class ColumnHeaderCollection : global::Lumina.Forms.ColumnHeaderCollection
    {
        public ColumnHeaderCollection(ListView owner) : base(owner, owner?._columnData ?? []) { }
        public new System.Collections.IEnumerator GetEnumerator() => base.GetEnumerator();
    }
}
