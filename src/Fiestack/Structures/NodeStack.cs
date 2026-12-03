namespace Fiestack.Structures;

public sealed class StackNode<T> where T : class
{
    public T Data { get; }
    public StackNode<T>? Below { get; }

    public StackNode(T data, StackNode<T>? below)
    {
        Data = data;
        Below = below;
    }
}

public class NodeStack<T> where T : class
{
    private StackNode<T>? _top;
    private int _count;

    public int Count => _count;

    public bool IsEmpty() => _top == null;

    public void Push(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _top = new StackNode<T>(item, _top);
        _count++;
    }

    public T Pop()
    {
        if (_top == null) throw new InvalidOperationException("Cannot pop: the stack is empty.");
        var data = _top.Data;
        _top = _top.Below;
        _count--;
        return data;
    }

    public bool TryPop(out T? item)
    {
        if (_top == null)
        {
            item = null;
            return false;
        }
        item = Pop();
        return true;
    }

    public T? Peek() => _top?.Data;

    public void Clear()
    {
        _top = null;
        _count = 0;
    }

    public T[] ToArrayTopFirst()
    {
        var result = new T[_count];
        int i = 0;
        for (var node = _top; node != null; node = node.Below) result[i++] = node.Data;
        return result;
    }

    public T[] ToArrayBottomFirst()
    {
        var result = new T[_count];
        int i = _count - 1;
        for (var node = _top; node != null; node = node.Below) result[i--] = node.Data;
        return result;
    }

    public T? Find(Func<T, bool> match)
    {
        for (var node = _top; node != null; node = node.Below)
            if (match(node.Data)) return node.Data;
        return null;
    }
}
