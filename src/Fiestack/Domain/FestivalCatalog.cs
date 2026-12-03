namespace Fiestack.Domain;

public sealed class FestivalCatalog
{
    private readonly Category[] _categories;
    private readonly Region[] _regions;
    private readonly Festival[] _festivals;

    public FestivalCatalog(Category[] categories, Region[] regions, Festival[] festivals)
    {
        _categories = categories.OrderBy(c => c.SortOrder).ThenBy(c => c.Id).ToArray();
        _regions = regions.OrderBy(r => r.SortOrder).ThenBy(r => r.Id).ToArray();
        _festivals = festivals.OrderBy(f => CategoryOrder(f.CategoryId)).ThenBy(f => f.SortOrder).ThenBy(f => f.Id).ToArray();
    }

    public static FestivalCatalog Empty { get; } = new(Array.Empty<Category>(), Array.Empty<Region>(), Array.Empty<Festival>());

    public Category[] Categories => _categories;
    public Region[] Regions => _regions;
    public Festival[] Festivals => _festivals;
    public int Count => _festivals.Length;

    private int CategoryOrder(int categoryId)
    {
        for (int i = 0; i < _categories.Length; i++)
            if (_categories[i].Id == categoryId) return i;
        return int.MaxValue;
    }

    public Category? FindCategory(int id) => Array.Find(_categories, c => c.Id == id);
    public Category? FindCategory(string slug) => Array.Find(_categories, c => string.Equals(c.Slug, slug, StringComparison.OrdinalIgnoreCase));
    public Region? FindRegion(int id) => Array.Find(_regions, r => r.Id == id);
    public Festival? FindFestival(int id) => Array.Find(_festivals, f => f.Id == id);

    public Festival[] InCategory(int categoryId) => Array.FindAll(_festivals, f => f.CategoryId == categoryId);

    public int CountInCategory(int categoryId)
    {
        int n = 0;
        foreach (var f in _festivals) if (f.CategoryId == categoryId) n++;
        return n;
    }

    public Festival[] Filter(int? categoryId = null, int? regionId = null, int? month = null, string? query = null)
    {
        string needle = TextFold.Fold(query);
        return Array.FindAll(_festivals, f =>
            (categoryId == null || f.CategoryId == categoryId) &&
            (regionId == null || f.RegionId == regionId) &&
            (month == null || (month == Months.Movable ? f.MonthNo == null : f.MonthNo == month)) &&
            (needle.Length == 0 || TextFold.Fold(f.Name).Contains(needle) || TextFold.Fold(f.Location).Contains(needle)));
    }

    public Festival[] Search(string query) => string.IsNullOrWhiteSpace(query) ? Array.Empty<Festival>() : Filter(query: query);

    public Festival[] HappeningIn(int month) => Filter(month: month);

    public Festival? Neighbor(int festivalId, int step)
    {
        var current = FindFestival(festivalId);
        if (current == null) return null;
        var list = InCategory(current.CategoryId);
        int index = Array.FindIndex(list, f => f.Id == festivalId);
        int n = list.Length;
        int next = ((index + step) % n + n) % n;
        return list[next];
    }

    public int PositionInCategory(int festivalId)
    {
        var current = FindFestival(festivalId);
        if (current == null) return -1;
        return Array.FindIndex(InCategory(current.CategoryId), f => f.Id == festivalId);
    }
}
