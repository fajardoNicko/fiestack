using Fiestack.Domain;

namespace Fiestack.Structures;

public sealed class ScreenStack : NodeStack<Screen>
{
    public static ScreenStack FromBottomFirst(IEnumerable<Screen>? screens)
    {
        var stack = new ScreenStack();
        if (screens == null) return stack;
        foreach (var screen in screens)
            if (screen != null) stack.Push(screen);
        return stack;
    }

    public int PopTo(int level)
    {
        if (level < 1 || level > Count)
            throw new ArgumentOutOfRangeException(nameof(level), $"Level must be between 1 and {Count}.");
        int popped = 0;
        while (Count > level)
        {
            Pop();
            popped++;
        }
        return popped;
    }

    public Screen ReplaceTop(Screen screen)
    {
        var old = Pop();
        Push(screen);
        return old;
    }
}
