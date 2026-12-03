using Fiestack.Domain;
using Fiestack.Structures;

namespace Fiestack.Tests;

public class ScreenStackTests
{
    [Fact]
    public void New_stack_is_empty_with_null_peek()
    {
        var s = new ScreenStack();
        Assert.True(s.IsEmpty());
        Assert.Equal(0, s.Count);
        Assert.Null(s.Peek());
        Assert.Empty(s.ToArrayTopFirst());
    }

    [Fact]
    public void Push_then_pop_is_last_in_first_out()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Push(Screen.ForCategory(1));
        s.Push(Screen.ForFestival(7));
        Assert.Equal(3, s.Count);
        Assert.False(s.IsEmpty());

        Assert.Equal(Screen.ForFestival(7), s.Pop());
        Assert.Equal(Screen.ForCategory(1), s.Pop());
        Assert.Equal(Screen.Home(), s.Pop());
        Assert.True(s.IsEmpty());
        Assert.Equal(0, s.Count);
    }

    [Fact]
    public void Peek_returns_top_without_removing_it()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Push(Screen.ForCategory(2));
        Assert.Equal(Screen.ForCategory(2), s.Peek());
        Assert.Equal(Screen.ForCategory(2), s.Peek());
        Assert.Equal(2, s.Count);
    }

    [Fact]
    public void Pop_on_empty_stack_throws_and_TryPop_returns_false()
    {
        var s = new ScreenStack();
        var ex = Assert.Throws<InvalidOperationException>(() => s.Pop());
        Assert.Contains("empty", ex.Message);
        Assert.False(s.TryPop(out var item));
        Assert.Null(item);
        Assert.Equal(0, s.Count);
    }

    [Fact]
    public void Pop_after_emptying_still_throws_and_stack_stays_usable()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Pop();
        Assert.Throws<InvalidOperationException>(() => s.Pop());
        s.Push(Screen.ForCategory(3));
        Assert.Equal(1, s.Count);
        Assert.Equal(Screen.ForCategory(3), s.Peek());
    }

    [Fact]
    public void Clear_empties_the_stack()
    {
        var s = new ScreenStack();
        for (int i = 1; i <= 5; i++) s.Push(Screen.ForFestival(i));
        s.Clear();
        Assert.True(s.IsEmpty());
        Assert.Equal(0, s.Count);
        Assert.Null(s.Peek());
        s.Clear();
        Assert.True(s.IsEmpty());
    }

    [Fact]
    public void Traversal_returns_top_first_and_bottom_first()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Push(Screen.ForCategory(1));
        s.Push(Screen.ForFestival(9));
        Assert.Equal(new[] { ScreenKind.Festival, ScreenKind.Category, ScreenKind.Home }, s.ToArrayTopFirst().Select(x => x.Kind));
        Assert.Equal(new[] { ScreenKind.Home, ScreenKind.Category, ScreenKind.Festival }, s.ToArrayBottomFirst().Select(x => x.Kind));
    }

    [Fact]
    public void FromBottomFirst_rebuilds_the_same_stack_by_pushing()
    {
        var original = new ScreenStack();
        original.Push(Screen.Home());
        original.Push(Screen.ForCategory(4, regionId: 2, month: 10));
        original.Push(Screen.ForFestival(30));
        var rebuilt = ScreenStack.FromBottomFirst(original.ToArrayBottomFirst());
        Assert.Equal(original.Count, rebuilt.Count);
        Assert.Equal(original.ToArrayTopFirst(), rebuilt.ToArrayTopFirst());
        Assert.Equal(10, rebuilt.ToArrayBottomFirst()[1].Month);
        Assert.True(ScreenStack.FromBottomFirst(null).IsEmpty());
    }

    [Fact]
    public void PopTo_keeps_requested_number_of_levels()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Push(Screen.ForCategory(1));
        s.Push(Screen.ForFestival(2));
        s.Push(Screen.ForFestival(3));
        Assert.Equal(2, s.PopTo(2));
        Assert.Equal(Screen.ForCategory(1), s.Peek());
        Assert.Equal(0, s.PopTo(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => s.PopTo(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => s.PopTo(3));
    }

    [Fact]
    public void ReplaceTop_swaps_only_the_top_screen()
    {
        var s = new ScreenStack();
        s.Push(Screen.Home());
        s.Push(Screen.ForFestival(1));
        var old = s.ReplaceTop(Screen.ForFestival(2));
        Assert.Equal(Screen.ForFestival(1), old);
        Assert.Equal(2, s.Count);
        Assert.Equal(Screen.ForFestival(2), s.Peek());
        Assert.Throws<InvalidOperationException>(() => new ScreenStack().ReplaceTop(Screen.Home()));
    }

    [Fact]
    public void Push_null_is_rejected()
    {
        var s = new ScreenStack();
        Assert.Throws<ArgumentNullException>(() => s.Push(null!));
        Assert.True(s.IsEmpty());
    }
}

public class PassportStackTests
{
    private static PassportStamp Stamp(int festivalId, int savedId = 0) =>
        new() { FestivalId = festivalId, SavedId = savedId == 0 ? festivalId : savedId, VisitorId = "v1", SavedAt = new DateTime(2026, 12, 3).AddMinutes(savedId) };

    [Fact]
    public void Saved_stamps_are_listed_newest_first()
    {
        var p = new PassportStack();
        p.Push(Stamp(1));
        p.Push(Stamp(2));
        p.Push(Stamp(3));
        Assert.Equal(new[] { 3, 2, 1 }, p.ToArrayTopFirst().Select(s => s.FestivalId));
        Assert.Equal(3, p.Peek()!.FestivalId);
    }

    [Fact]
    public void Remove_from_middle_keeps_order_of_the_rest()
    {
        var p = new PassportStack();
        for (int i = 1; i <= 4; i++) p.Push(Stamp(i));
        var removed = p.Remove(2);
        Assert.NotNull(removed);
        Assert.Equal(2, removed!.FestivalId);
        Assert.Equal(new[] { 4, 3, 1 }, p.ToArrayTopFirst().Select(s => s.FestivalId));
        Assert.Equal(3, p.Count);
    }

    [Fact]
    public void Remove_missing_returns_null_and_changes_nothing()
    {
        var p = new PassportStack();
        p.Push(Stamp(1));
        p.Push(Stamp(2));
        Assert.Null(p.Remove(99));
        Assert.Equal(new[] { 2, 1 }, p.ToArrayTopFirst().Select(s => s.FestivalId));
        Assert.Null(new PassportStack().Remove(1));
    }

    [Fact]
    public void Resaving_moves_the_stamp_to_the_top_without_duplicates()
    {
        var p = new PassportStack();
        p.Push(Stamp(1));
        p.Push(Stamp(2));
        p.Push(Stamp(3));
        Assert.True(p.PushOrMoveToTop(Stamp(1, 10)));
        Assert.Equal(new[] { 1, 3, 2 }, p.ToArrayTopFirst().Select(s => s.FestivalId));
        Assert.Equal(3, p.Count);
        Assert.False(p.PushOrMoveToTop(Stamp(4)));
        Assert.Equal(4, p.Count);
        Assert.True(p.Contains(3));
        Assert.False(p.Contains(42));
    }
}
