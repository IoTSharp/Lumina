using System.Collections;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

public sealed class M0CollectionOwnershipTests
{
    [Fact]
    public void ItemCollectionViews_ShareInsertionReplacementAndRemovalWithOwner()
    {
        using ListView list = new();
        ListViewItem first = list.Items.Add("first");
        ListView.ListViewItemCollection items = new(list);
        ListViewItem second = new("second") { Name = "key" };
        items.Insert(0, second);

        Assert.Same(second, list.Items["key"]);
        Assert.Same(first, items[1]);
        Assert.Equal(0, second.Index);
        Assert.Equal(1, first.Index);
        Assert.Throws<ArgumentException>(() => list.Items.Add(second));

        ListViewItem replacement = new("replacement");
        ((IList)items)[0] = replacement;
        Assert.Null(second.ListView);
        Assert.Same(replacement, list.Items[0]);
        replacement.Remove();
        Assert.Null(replacement.ListView);
        Assert.Same(first, Assert.Single(items));
        Assert.False(list.IsHandleCreated);
    }

    [Fact]
    public void ColumnCollectionViews_ShareInsertionAndDisposalWithOwner()
    {
        using ListView list = new();
        ListView.ColumnHeaderCollection columns = new(list);
        using ColumnHeader first = list.Columns.Add("first");
        ColumnHeader second = columns.Add("key", "second");

        Assert.Same(first, columns[0]);
        Assert.Same(second, list.Columns["key"]);
        Assert.Equal(1, second.Index);
        second.Dispose();
        Assert.Null(second.ListView);
        Assert.Same(first, Assert.Single(columns));
        columns.Clear();
        Assert.Empty(list.Columns);
        Assert.Null(first.ListView);
        Assert.False(list.IsHandleCreated);
    }

    [Fact]
    public void StandaloneCollectionEdits_DoNotDetachObjectsNowOwnedByAListView()
    {
        using ListView list = new();
        using ListView other = new();
        ListViewItemCollection items = new();
        ColumnHeaderCollection columns = new();
        ListViewGroupCollection groups = new();
        ListViewItem item = items.Add("item");
        using ColumnHeader column = columns.Add("column");
        ListViewGroup group = groups.Add("group", "header");
        list.Groups.Add(group);
        list.Items.Add(item);
        list.Columns.Add(column);
        item.Group = group;

        items[0] = new ListViewItem("replacement");
        columns.Clear();
        groups.RemoveAt(0);

        Assert.Same(list, item.ListView);
        Assert.Same(list, column.ListView);
        Assert.Same(list, group.ListView);
        Assert.Same(group, item.Group);
        Assert.Throws<ArgumentException>(() => other.Items.Add(item));
        Assert.Throws<ArgumentException>(() => other.Columns.Add(column));
        Assert.Throws<ArgumentException>(() => other.Groups.Add(group));
    }
}
