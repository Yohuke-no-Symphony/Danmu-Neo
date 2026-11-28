using System.Collections;
using System.Collections.Specialized;

namespace Yohuke.DanmuNeo.ViewModels.Items;

internal sealed class ReversedFeedItems : IList, INotifyCollectionChanged, IDisposable
{
    private readonly IList source;
    private readonly INotifyCollectionChanged sourceChanges;

    internal ReversedFeedItems(IList source)
    {
        this.source = source;
        sourceChanges = (INotifyCollectionChanged)source;
        sourceChanges.CollectionChanged += OnSourceCollectionChanged;
    }

    /// <inheritdoc/>
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc/>
    public int Count => source.Count;

    bool IList.IsReadOnly => true;
    bool IList.IsFixedSize => true;
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => source.SyncRoot;

    object? IList.this[int index]
    {
        get => source[Count - index - 1];
        set => throw new NotSupportedException();
    }

    int IList.Add(object? value) => throw new NotSupportedException();
    void IList.Clear() => throw new NotSupportedException();
    void IList.Insert(int index, object? value) => throw new NotSupportedException();
    void IList.Remove(object? value) => throw new NotSupportedException();
    void IList.RemoveAt(int index) => throw new NotSupportedException();
    bool IList.Contains(object? value) => IndexOf(value) >= 0;

    /// <inheritdoc/>
    public int IndexOf(object? value)
    {
        for (var index = Count - 1; index >= 0; index--)
        {
            if (Equals(source[index], value))
            {
                return Count - index - 1;
            }
        }

        return -1;
    }

    void ICollection.CopyTo(Array array, int index)
    {
        this.Cast<object?>().ToArray().CopyTo(array, index);
    }

    /// <inheritdoc/>
    public IEnumerator GetEnumerator()
    {
        for (var index = Count - 1; index >= 0; index--)
        {
            yield return source[index];
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        sourceChanges.CollectionChanged -= OnSourceCollectionChanged;
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (CollectionChanged is not { } changed)
        {
            return;
        }

        NotifyCollectionChangedEventArgs reversedChange = e.Action switch
        {
            NotifyCollectionChangedAction.Add when e.NewItems is { } added && e.NewStartingIndex >= 0 =>
                new(e.Action, Reverse(added), ReverseIndex(e.NewStartingIndex, added.Count)),
            NotifyCollectionChangedAction.Remove when e.OldItems is { } removed && e.OldStartingIndex >= 0 =>
                new(e.Action, Reverse(removed), Count - e.OldStartingIndex),
            NotifyCollectionChangedAction.Replace when e.NewItems is { } replacements && e.OldItems is { } replaced &&
                                                       e.NewStartingIndex >= 0 =>
                new(e.Action, Reverse(replacements), Reverse(replaced), ReverseIndex(e.NewStartingIndex, replacements.Count)),
            NotifyCollectionChangedAction.Move when e.NewItems is { } moved && e.NewStartingIndex >= 0 &&
                                                    e.OldStartingIndex >= 0 =>
                new(e.Action, Reverse(moved), ReverseIndex(e.NewStartingIndex, moved.Count),
                    ReverseIndex(e.OldStartingIndex, moved.Count)),
            NotifyCollectionChangedAction.Reset => e,
            _ => new(NotifyCollectionChangedAction.Reset)
        };
        changed(this, reversedChange);
    }

    private int ReverseIndex(int index, int count)
    {
        return Count - index - count;
    }

    private static IList Reverse(IList items)
    {
        return items.Cast<object?>().Reverse().ToArray();
    }
}
