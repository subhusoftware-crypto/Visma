using System.Collections;
using System.ComponentModel;
using System.Data;

namespace Subhu.UI.WinForms;

/// <summary>The rows of the application: any list, or the rows of a table.</summary>
internal sealed class GridSource : IDisposable
{
    private readonly IList _list;
    private readonly DataView? _ownView;
    private readonly Type? _itemType;

    public GridSource(object source)
    {
        if (source is DataTable table)
        {
            // An own view, so that the default view of the application can be filtered without an effect here.
            _ownView = new DataView(table);
            source = _ownView;
        }

        _list = source as IList ?? (source as IListSource)?.GetList()
            ?? throw new ArgumentException("Use a list, a DataTable or a DataView.", nameof(source));
        _itemType = ListBindingHelper.GetListItemType(_list);
        Fields = ListBindingHelper.GetListItemProperties(_list);
        if (_list is IBindingList { SupportsChangeNotification: true } binding)
        {
            binding.ListChanged += OnListChanged;
        }
    }

    /// <summary>Raised when something else than the grid changed the list.</summary>
    public event EventHandler<ListChangedEventArgs>? Changed;

    public PropertyDescriptorCollection Fields { get; }

    /// <summary>A structure is copied when it is read, so changes would be lost.</summary>
    public bool CanEditItems => _itemType is not { IsValueType: true };

    /// <summary>Set while the grid itself changes the list.</summary>
    public bool IsWriting { get; set; }

    public IEnumerable<object> Items => _list.Cast<object?>().OfType<object>();

    /// <summary>The object that stays the same for a row. A view can create a new wrapper for the same row.</summary>
    public static object IdentityOf(object item) => item is DataRowView view ? view.Row : item;

    public bool CanAdd(Func<object>? factory) =>
        factory is not null
        || (_list is IBindingList binding
            ? binding.AllowNew
            : !_list.IsFixedSize && !_list.IsReadOnly && _itemType is { IsAbstract: false } && _itemType.GetConstructor(Type.EmptyTypes) is not null);

    public object Add(Func<object>? factory) => Write(() =>
    {
        if (factory is null && _list is IBindingList { AllowNew: true } binding && binding.AddNew() is { } added)
        {
            return added;
        }

        var item = factory?.Invoke() ?? Activator.CreateInstance(_itemType!)!;
        _list.Add(item);
        return item;
    });

    /// <summary>Completes a new row. A table then checks its rules, and throws when one is broken.</summary>
    public void EndNew(object item) => Write(() =>
    {
        if (item is DataRowView view)
        {
            view.EndEdit();
        }
        else if (_list is ICancelAddNew adding && IndexOf(item) is >= 0 and var index)
        {
            adding.EndNew(index);
        }

        return 0;
    });

    public void Remove(object item, bool isNew) => Write(() =>
    {
        if (item is DataRowView view)
        {
            if (isNew && view.IsNew)
            {
                view.CancelEdit();
            }
            else
            {
                view.Delete();
            }
        }
        else if (IndexOf(item) is >= 0 and var index)
        {
            _list.RemoveAt(index);
        }

        return 0;
    });

    public T Write<T>(Func<T> action)
    {
        IsWriting = true;
        try
        {
            return action();
        }
        finally
        {
            IsWriting = false;
        }
    }

    public void Dispose()
    {
        if (_list is IBindingList { SupportsChangeNotification: true } binding)
        {
            binding.ListChanged -= OnListChanged;
        }

        _ownView?.Dispose();
    }

    private void OnListChanged(object? sender, ListChangedEventArgs e)
    {
        if (!IsWriting)
        {
            Changed?.Invoke(this, e);
        }
    }

    // Not IList.IndexOf: two rows with the same contents can be equal.
    private int IndexOf(object item)
    {
        for (var index = 0; index < _list.Count; index++)
        {
            if (ReferenceEquals(_list[index], item))
            {
                return index;
            }
        }

        return -1;
    }
}
