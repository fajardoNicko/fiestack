using Fiestack.Domain;
using Fiestack.Services;
using Fiestack.Structures;

namespace Fiestack.Tests;

public class NavigatorTests
{
    private static readonly FestivalCatalog Catalog = BuildCatalog();

    private static FestivalCatalog BuildCatalog()
    {
        var categories = new[]
        {
            new Category { Id = 1, Slug = "religious", Name = "Religious / Patron Saint", SortOrder = 1 },
            new Category { Id = 2, Slug = "harvest", Name = "Harvest / Agricultural", SortOrder = 2 },
        };
        var regions = new[]
        {
            new Region { Id = 1, Name = "NCR", SortOrder = 1 },
            new Region { Id = 2, Name = "Region VII – Central Visayas", SortOrder = 2 },
            new Region { Id = 3, Name = "Region IV-A – CALABARZON", SortOrder = 3 },
        };
        var festivals = new[]
        {
            new Festival { Id = 1, CategoryId = 1, RegionId = 2, Name = "Sinulog", Location = "Cebu City", MonthNo = 1, SortOrder = 1 },
            new Festival { Id = 2, CategoryId = 1, RegionId = 1, Name = "Feast of the Black Nazarene", Location = "Quiapo, Manila", MonthNo = 1, SortOrder = 2 },
            new Festival { Id = 3, CategoryId = 1, RegionId = 1, Name = "Moriones", Location = "Marinduque", MonthNo = null, SortOrder = 3 },
            new Festival { Id = 4, CategoryId = 1, RegionId = 2, Name = "Peñafrancia", Location = "Naga City", MonthNo = 9, SortOrder = 4 },
            new Festival { Id = 5, CategoryId = 2, RegionId = 3, Name = "Pahiyas", Location = "Lucban, Quezon", MonthNo = 5, SortOrder = 1 },
            new Festival { Id = 6, CategoryId = 2, RegionId = 2, Name = "Bonga", Location = "Sibonga, Cebu", MonthNo = 8, SortOrder = 2 },
        };
        return new FestivalCatalog(categories, regions, festivals);
    }

    private static ScreenStack DrillDown(int categoryId = 1, int festivalId = 1)
    {
        var s = new ScreenStack();
        Navigator.Open(s);
        Navigator.OpenCategory(s, Catalog, categoryId);
        Navigator.OpenFestival(s, Catalog, festivalId);
        return s;
    }

    [Fact]
    public void Drill_down_pushes_home_category_and_summary()
    {
        var s = DrillDown();
        Assert.Equal(3, s.Count);
        Assert.Equal(new[] { ScreenKind.Home, ScreenKind.Category, ScreenKind.Festival }, s.ToArrayBottomFirst().Select(x => x.Kind));
        Assert.Equal(1, s.Peek()!.FestivalId);
    }

    [Fact]
    public void Back_restores_previous_screens_in_reverse_order_and_exit_from_home_closes()
    {
        var s = new ScreenStack();
        Navigator.Open(s);
        Navigator.OpenCategory(s, Catalog, 1);
        Navigator.Filter(s, Catalog, regionId: 1, month: null, query: null);
        Navigator.OpenFestival(s, Catalog, 2);

        Assert.False(Navigator.Back(s));
        var restored = s.Peek()!;
        Assert.Equal(ScreenKind.Category, restored.Kind);
        Assert.Equal(1, restored.CategoryId);
        Assert.Equal(1, restored.RegionId);

        Assert.False(Navigator.Back(s));
        Assert.Equal(ScreenKind.Home, s.Peek()!.Kind);

        Assert.True(Navigator.Back(s));
        Assert.True(s.IsEmpty());
        Assert.True(Navigator.Back(s));
        Assert.True(s.IsEmpty());
    }

    [Fact]
    public void Next_moves_within_the_same_category_and_wraps_around()
    {
        var s = DrillDown(1, 1);
        Assert.Equal("Feast of the Black Nazarene", Navigator.Step(s, Catalog, +1).Name);
        Assert.Equal("Moriones", Navigator.Step(s, Catalog, +1).Name);
        Assert.Equal("Peñafrancia", Navigator.Step(s, Catalog, +1).Name);
        Assert.Equal("Sinulog", Navigator.Step(s, Catalog, +1).Name);
        Assert.Equal(3, s.Count);
        Assert.Equal(new[] { ScreenKind.Home, ScreenKind.Category, ScreenKind.Festival }, s.ToArrayBottomFirst().Select(x => x.Kind));
    }

    [Fact]
    public void Previous_moves_backwards_and_wraps_to_last()
    {
        var s = DrillDown(1, 1);
        Assert.Equal("Peñafrancia", Navigator.Step(s, Catalog, -1).Name);
        Assert.Equal("Moriones", Navigator.Step(s, Catalog, -1).Name);
        Assert.Equal(3, s.Peek()!.FestivalId);
    }

    [Fact]
    public void Next_never_leaves_the_category_and_back_after_next_returns_to_the_list()
    {
        var s = DrillDown(2, 6);
        Assert.Equal("Pahiyas", Navigator.Step(s, Catalog, +1).Name);
        Assert.Equal("Bonga", Navigator.Step(s, Catalog, +1).Name);
        Assert.False(Navigator.Back(s));
        Assert.Equal(ScreenKind.Category, s.Peek()!.Kind);
        Assert.Equal(2, s.Peek()!.CategoryId);
    }

    [Fact]
    public void Next_on_a_non_summary_screen_is_rejected_and_stack_untouched()
    {
        var s = new ScreenStack();
        Navigator.Open(s);
        Navigator.OpenCategory(s, Catalog, 1);
        Assert.Throws<NavigationException>(() => Navigator.Step(s, Catalog, +1));
        Assert.Equal(2, s.Count);
        Assert.Throws<NavigationException>(() => Navigator.Step(new ScreenStack(), Catalog, +1));
    }

    [Fact]
    public void Single_festival_category_next_returns_same_festival()
    {
        var cat = new FestivalCatalog(
            new[] { new Category { Id = 1, Name = "Solo" } },
            new[] { new Region { Id = 1, Name = "NCR" } },
            new[] { new Festival { Id = 1, CategoryId = 1, RegionId = 1, Name = "Only One" } });
        var s = new ScreenStack();
        Navigator.OpenFestival(s, cat, 1);
        Assert.Equal("Only One", Navigator.Step(s, cat, +1).Name);
        Assert.Equal(3, s.Count);
    }

    [Fact]
    public void Breadcrumb_is_built_from_the_stack_bottom_to_top()
    {
        var s = DrillDown(1, 4);
        var crumbs = Navigator.Breadcrumb(s, Catalog);
        Assert.Equal(new[] { "Home", "Religious / Patron Saint", "Peñafrancia" }, crumbs.Select(c => c.Label));
        Assert.Equal(new[] { 1, 2, 3 }, crumbs.Select(c => c.Level));
        Assert.True(crumbs[2].IsCurrent);
        Assert.False(crumbs[0].IsCurrent);
    }

    [Fact]
    public void Jumping_to_a_breadcrumb_level_pops_everything_above_it()
    {
        var s = DrillDown(1, 1);
        Navigator.Step(s, Catalog, +1);
        Navigator.JumpTo(s, 1);
        Assert.Equal(1, s.Count);
        Assert.Equal(ScreenKind.Home, s.Peek()!.Kind);
    }

    [Fact]
    public void Opening_a_festival_on_an_empty_stack_builds_a_full_path()
    {
        var s = new ScreenStack();
        Navigator.OpenFestival(s, Catalog, 5);
        Assert.Equal(new[] { "Home", "Harvest / Agricultural", "Pahiyas" }, Navigator.Breadcrumb(s, Catalog).Select(c => c.Label));
    }

    [Fact]
    public void Opening_the_same_screen_twice_does_not_duplicate_it()
    {
        var s = DrillDown(1, 1);
        Navigator.OpenFestival(s, Catalog, 1);
        Assert.Equal(3, s.Count);
        var s2 = new ScreenStack();
        Navigator.OpenCategory(s2, Catalog, 2);
        Navigator.OpenCategory(s2, Catalog, 2);
        Assert.Equal(2, s2.Count);
    }

    [Fact]
    public void Unknown_ids_are_rejected()
    {
        var s = new ScreenStack();
        Assert.Throws<NavigationException>(() => Navigator.OpenCategory(s, Catalog, 99));
        Assert.Throws<NavigationException>(() => Navigator.OpenFestival(s, Catalog, 99));
        Assert.True(s.IsEmpty());
    }

    [Fact]
    public void Filter_replaces_the_category_screen_instead_of_pushing()
    {
        var s = new ScreenStack();
        Navigator.OpenCategory(s, Catalog, 1);
        Navigator.Filter(s, Catalog, 2, null, null);
        Navigator.Filter(s, Catalog, 2, 9, null);
        Assert.Equal(2, s.Count);
        Assert.Equal(9, s.Peek()!.Month);
        Assert.Throws<NavigationException>(() => Navigator.Filter(s, Catalog, 77, null, null));
        Assert.Throws<NavigationException>(() => Navigator.Filter(s, Catalog, null, 13, null));
        Navigator.OpenFestival(s, Catalog, 1);
        Assert.Throws<NavigationException>(() => Navigator.Filter(s, Catalog, 1, null, null));
    }

    [Fact]
    public void Search_pushes_once_and_replaces_previous_search()
    {
        var s = new ScreenStack();
        Navigator.Search(s, "  sinulog ");
        Navigator.Search(s, "pahiyas");
        Assert.Equal(2, s.Count);
        Assert.Equal("pahiyas", s.Peek()!.Query);
        Assert.Throws<NavigationException>(() => Navigator.Search(s, "   "));
    }

    [Fact]
    public void Category_region_and_month_filters_select_matching_festivals()
    {
        Assert.Equal(new[] { "Sinulog", "Feast of the Black Nazarene", "Moriones", "Peñafrancia" }, Catalog.Filter(categoryId: 1).Select(f => f.Name));
        Assert.Equal(new[] { "Feast of the Black Nazarene", "Moriones" }, Catalog.Filter(categoryId: 1, regionId: 1).Select(f => f.Name));
        Assert.Equal(new[] { "Sinulog", "Bonga" }, Catalog.Filter(regionId: 2, month: null).Where(f => f.MonthNo is 1 or 8).Select(f => f.Name));
        Assert.Equal(new[] { "Sinulog", "Feast of the Black Nazarene" }, Catalog.Filter(month: 1).Select(f => f.Name));
        Assert.Equal(new[] { "Moriones" }, Catalog.Filter(month: Months.Movable).Select(f => f.Name));
        Assert.Equal(new[] { "Peñafrancia" }, Catalog.Filter(categoryId: 1, regionId: 2, month: 9).Select(f => f.Name));
        Assert.Empty(Catalog.Filter(categoryId: 2, regionId: 1));
    }

    [Fact]
    public void Search_by_name_ignores_case_and_accents()
    {
        Assert.Equal("Peñafrancia", Assert.Single(Catalog.Search("PENAFRANCIA")).Name);
        Assert.Equal("Pahiyas", Assert.Single(Catalog.Search("lucban")).Name);
        Assert.Empty(Catalog.Search("zzz"));
        Assert.Empty(Catalog.Search("  "));
    }
}
