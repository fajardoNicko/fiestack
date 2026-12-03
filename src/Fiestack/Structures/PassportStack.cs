using Fiestack.Domain;

namespace Fiestack.Structures;

public sealed class PassportStack : NodeStack<PassportStamp>
{
    public bool Contains(int festivalId) => Find(s => s.FestivalId == festivalId) != null;

    public PassportStamp? Remove(int festivalId)
    {
        var holding = new NodeStack<PassportStamp>();
        PassportStamp? removed = null;
        while (!IsEmpty())
        {
            var top = Pop();
            if (top.FestivalId == festivalId)
            {
                removed = top;
                break;
            }
            holding.Push(top);
        }
        while (!holding.IsEmpty()) Push(holding.Pop());
        return removed;
    }

    public bool PushOrMoveToTop(PassportStamp stamp)
    {
        ArgumentNullException.ThrowIfNull(stamp);
        bool moved = Remove(stamp.FestivalId) != null;
        Push(stamp);
        return moved;
    }
}
