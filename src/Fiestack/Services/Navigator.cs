using Fiestack.Domain;
using Fiestack.Structures;

namespace Fiestack.Services;

public sealed class NavigationException : Exception
{
    public NavigationException(string message) : base(message) { }
}

public sealed record Crumb(int Level, string Label, ScreenKind Kind, bool IsCurrent);

public static class Navigator
{
    public const int MaxQueryLength = 60;

    public static void Open(ScreenStack stack)
    {
        if (stack.IsEmpty()) stack.Push(Screen.Home());
    }

    public static void OpenCategory(ScreenStack stack, FestivalCatalog catalog, int categoryId)
    {
        if (catalog.FindCategory(categoryId) == null) throw new NavigationException("That category doesn’t exist.");
        Open(stack);
        var top = stack.Peek()!;
        if (top.Kind == ScreenKind.Category && top.CategoryId == categoryId) return;
        stack.Push(Screen.ForCategory(categoryId));
    }

    public static Festival OpenFestival(ScreenStack stack, FestivalCatalog catalog, int festivalId)
    {
        var festival = catalog.FindFestival(festivalId) ?? throw new NavigationException("That festival isn’t in the list.");
        if (stack.IsEmpty())
        {
            stack.Push(Screen.Home());
            stack.Push(Screen.ForCategory(festival.CategoryId));
        }
        var top = stack.Peek()!;
        if (top.Kind == ScreenKind.Festival && top.FestivalId == festivalId) return festival;
        stack.Push(Screen.ForFestival(festivalId));
        return festival;
    }

    public static bool Back(ScreenStack stack)
    {
        if (stack.Count <= 1)
        {
            stack.Clear();
            return true;
        }
        stack.Pop();
        return false;
    }

    public static void JumpTo(ScreenStack stack, int level) => stack.PopTo(level);

    public static Festival Step(ScreenStack stack, FestivalCatalog catalog, int step)
    {
        var top = stack.Peek();
        if (top == null || top.Kind != ScreenKind.Festival || top.FestivalId == null)
            throw new NavigationException("Next and Previous only work on a festival summary.");
        var next = catalog.Neighbor(top.FestivalId.Value, step) ?? throw new NavigationException("That festival isn’t in the list.");
        stack.Pop();
        stack.Push(Screen.ForFestival(next.Id));
        return next;
    }

    public static Screen Filter(ScreenStack stack, FestivalCatalog catalog, int? regionId, int? month, string? query)
    {
        var top = stack.Peek();
        if (top == null || top.Kind != ScreenKind.Category)
            throw new NavigationException("Filters work on a category list. Open a category first.");
        if (regionId != null && catalog.FindRegion(regionId.Value) == null) throw new NavigationException("Unknown region. Pick one from the chips.");
        if (month != null && !Months.IsValidFilter(month.Value)) throw new NavigationException("Unknown month. Pick one from the chips.");
        var filtered = Screen.ForCategory(top.CategoryId!.Value, regionId, month, CleanQuery(query));
        stack.ReplaceTop(filtered);
        return filtered;
    }

    public static Screen Search(ScreenStack stack, string? query)
    {
        var q = CleanQuery(query) ?? throw new NavigationException("Type a festival name to search, e.g. “Sinulog”.");
        Open(stack);
        var search = Screen.ForSearch(q);
        if (stack.Peek()!.Kind == ScreenKind.Search) stack.ReplaceTop(search);
        else stack.Push(search);
        return search;
    }

    public static string? CleanQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return null;
        var q = query.Trim();
        return q.Length > MaxQueryLength ? q[..MaxQueryLength] : q;
    }

    public static Crumb[] Breadcrumb(ScreenStack stack, FestivalCatalog catalog)
    {
        var topFirst = stack.ToArrayTopFirst();
        var crumbs = new Crumb[topFirst.Length];
        for (int i = 0; i < topFirst.Length; i++)
        {
            int level = topFirst.Length - i;
            crumbs[level - 1] = new Crumb(level, Label(topFirst[i], catalog), topFirst[i].Kind, i == 0);
        }
        return crumbs;
    }

    public static string Label(Screen screen, FestivalCatalog catalog) => screen.Kind switch
    {
        ScreenKind.Home => "Home",
        ScreenKind.Category => catalog.FindCategory(screen.CategoryId ?? 0)?.Name ?? "Category",
        ScreenKind.Search => $"Search “{screen.Query}”",
        ScreenKind.Festival => catalog.FindFestival(screen.FestivalId ?? 0)?.Name ?? "Festival",
        _ => "Screen",
    };
}
