using Fiestack.Data;
using Fiestack.Domain;
using Fiestack.Services;
using Fiestack.Structures;

namespace Fiestack.Tests;

public sealed class PersistenceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fiestack-tests-" + Guid.NewGuid().ToString("N"));
    private readonly FiestackDb _db;
    private DateTime _now = new(2026, 12, 3, 10, 0, 0);
    private const string Visitor = "0123456789abcdef0123456789abcdef";
    private const string OtherVisitor = "fedcba9876543210fedcba9876543210";

    public PersistenceTests()
    {
        _db = new FiestackDb(Path.Combine(_dir, "fiestack.db"));
        _db.EnsureCreated();
    }

    private FiestaService NewService() => new(_db, () => _now);

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private int Id(FiestaService svc, string name) => svc.Catalog.Festivals.Single(f => f.Name == name).Id;

    [Fact]
    public void Seed_loads_the_42_appendix_festivals_into_8_categories_and_13_regions()
    {
        var c = NewService().Catalog;
        Assert.Equal(42, c.Count);
        Assert.Equal(8, c.Categories.Length);
        Assert.Equal(13, c.Regions.Length);
        Assert.Equal(new[] { 9, 7, 6, 4, 3, 6, 4, 3 }, c.Categories.Select(cat => c.CountInCategory(cat.Id)));
        Assert.Equal("Religious / Patron Saint", c.Categories[0].Name);
        Assert.Equal("Islamic / Muslim", c.Categories[7].Name);
    }

    [Fact]
    public void Seed_preserves_location_region_and_date_text_exactly()
    {
        var c = NewService().Catalog;
        var sinulog = c.Festivals.Single(f => f.Name == "Sinulog");
        Assert.Equal("Cebu City", sinulog.Location);
        Assert.Equal("Region VII – Central Visayas", sinulog.RegionName);
        Assert.Equal("3rd Sunday", sinulog.DateText);
        Assert.Equal(1, sinulog.MonthNo);
        var paraw = c.Festivals.Single(f => f.Name == "Paraw Regatta");
        Assert.Equal("Iloilo City – Guimaras", paraw.Location);
        Assert.Equal(2, paraw.MonthNo);
        Assert.Equal("Dalit Festival", c.Festivals.Single(f => f.Location == "Tangub City, Misamis Occ.").Name);
        Assert.Equal("City anniversary (verify date)", c.Festivals.Single(f => f.Name == "Hinugyaw").DateText);
    }

    [Fact]
    public void Movable_feasts_have_no_month_and_every_festival_shows_verification()
    {
        var c = NewService().Catalog;
        Assert.Equal(new[] { "Moriones", "Hinugyaw", "Eid'l Fitr", "Eid'l Adha", "Mawlid (Maulid un-Nabi)" }, c.Filter(month: Months.Movable).Select(f => f.Name));
        Assert.All(c.Festivals, f =>
        {
            Assert.Equal(Verification.DefaultSource, f.Source);
            Assert.NotEqual(Verification.Verified, f.VerificationStatus);
            Assert.False(string.IsNullOrWhiteSpace(f.History));
            Assert.Equal(f.Photo?.Path, f.ImagePath);
        });
    }

    [Fact]
    public void Month_and_region_counts_match_appendix_A2_and_A3()
    {
        var c = NewService().Catalog;
        int[] perMonth = { 4, 9, 0, 0, 3, 2, 2, 2, 3, 6, 2, 4 };
        for (int m = 1; m <= 12; m++) Assert.Equal(perMonth[m - 1], c.Filter(month: m).Length);
        int Region(string name) => c.Regions.Single(r => r.Name == name).Id;
        Assert.Equal(3, c.Filter(regionId: Region("NCR")).Length);
        Assert.Equal(5, c.Filter(regionId: Region("Region VI – Western Visayas")).Length);
        Assert.Equal(5, c.Filter(regionId: Region("Region VII – Central Visayas")).Length);
        Assert.Equal(5, c.Filter(regionId: Region("Nationwide")).Length);
        Assert.Single(c.Filter(regionId: Region("MIMAROPA")));
        var religious = c.Categories[0].Id;
        Assert.Equal(new[] { "Sinulog", "Kabkaban" }, c.Filter(religious, Region("Region VII – Central Visayas")).Select(f => f.Name));
        Assert.Equal(new[] { "Giant Lantern Festival", "Belenismo sa Tarlac", "Simbang Gabi", "UP Lantern Parade" }, c.HappeningIn(12).Select(f => f.Name));
    }

    [Fact]
    public void Saved_festivals_survive_restart_newest_first()
    {
        var svc = NewService();
        Assert.Equal(SaveOutcome.Added, svc.Save(Visitor, Id(svc, "Sinulog")));
        _now = _now.AddMinutes(1);
        svc.Save(Visitor, Id(svc, "Pahiyas"));
        _now = _now.AddMinutes(1);
        svc.Save(Visitor, Id(svc, "Simbang Gabi"));
        Assert.Equal(new[] { "Simbang Gabi", "Pahiyas", "Sinulog" }, svc.Passport(Visitor).Select(s => svc.Catalog.FindFestival(s.FestivalId)!.Name));

        var restarted = NewService();
        Assert.Equal(new[] { "Simbang Gabi", "Pahiyas", "Sinulog" }, restarted.Passport(Visitor).Select(s => restarted.Catalog.FindFestival(s.FestivalId)!.Name));
        Assert.Equal(new DateTime(2026, 12, 3, 10, 2, 0), restarted.Passport(Visitor)[0].SavedAt);
        Assert.True(restarted.IsSaved(Visitor, Id(restarted, "Pahiyas")));
    }

    [Fact]
    public void Resaving_moves_to_top_without_duplicates_and_survives_restart()
    {
        var svc = NewService();
        svc.Save(Visitor, Id(svc, "Sinulog"));
        svc.Save(Visitor, Id(svc, "MassKara"));
        Assert.Equal(SaveOutcome.MovedToTop, svc.Save(Visitor, Id(svc, "Sinulog")));
        Assert.Equal(2, svc.PassportCount(Visitor));

        var restarted = NewService();
        Assert.Equal(new[] { "Sinulog", "MassKara" }, restarted.Passport(Visitor).Select(s => restarted.Catalog.FindFestival(s.FestivalId)!.Name));
    }

    [Fact]
    public void Removing_a_stamp_persists()
    {
        var svc = NewService();
        svc.Save(Visitor, Id(svc, "Sinulog"));
        svc.Save(Visitor, Id(svc, "Kadayawan"));
        svc.Save(Visitor, Id(svc, "Panagbenga"));
        Assert.True(svc.Remove(Visitor, Id(svc, "Kadayawan")));
        Assert.False(svc.Remove(Visitor, Id(svc, "Kadayawan")));

        var restarted = NewService();
        Assert.Equal(new[] { "Panagbenga", "Sinulog" }, restarted.Passport(Visitor).Select(s => restarted.Catalog.FindFestival(s.FestivalId)!.Name));
    }

    [Fact]
    public void Passports_are_kept_separately_per_visitor()
    {
        var svc = NewService();
        svc.Save(Visitor, Id(svc, "Sinulog"));
        svc.Save(OtherVisitor, Id(svc, "Moriones"));
        var restarted = NewService();
        Assert.Equal(Id(restarted, "Sinulog"), Assert.Single(restarted.Passport(Visitor)).FestivalId);
        Assert.Equal(Id(restarted, "Moriones"), Assert.Single(restarted.Passport(OtherVisitor)).FestivalId);
        Assert.Empty(restarted.Passport("ffffffffffffffffffffffffffffffff"));
    }

    [Fact]
    public void Invalid_visitor_or_festival_is_rejected()
    {
        var svc = NewService();
        Assert.Throws<FiestaException>(() => svc.Save("not-a-visitor", Id(svc, "Sinulog")));
        Assert.Throws<FiestaException>(() => svc.Save(Visitor, 9999));
        Assert.Equal(0, svc.PassportCount(Visitor));
        Assert.False(svc.Remove("bad", 1));
    }

    [Fact]
    public void Ensure_created_twice_does_not_duplicate_seed()
    {
        _db.EnsureCreated();
        Assert.Equal(42, NewService().Catalog.Count);
    }

    [Fact]
    public void Navigation_over_seeded_catalog_walks_whole_category_with_next()
    {
        var svc = NewService();
        var stack = new ScreenStack();
        var holiday = svc.Catalog.Categories.Single(c => c.Slug == "holiday");
        Navigator.OpenCategory(stack, svc.Catalog, holiday.Id);
        Navigator.OpenFestival(stack, svc.Catalog, Id(svc, "Giant Lantern Festival"));
        var seen = new List<string> { "Giant Lantern Festival" };
        for (int i = 0; i < 4; i++) seen.Add(Navigator.Step(stack, svc.Catalog, +1).Name);
        Assert.Equal(new[] { "Giant Lantern Festival", "Belenismo sa Tarlac", "Simbang Gabi", "UP Lantern Parade", "Giant Lantern Festival" }, seen);
        Assert.Equal(3, stack.Count);
        Navigator.Back(stack);
        Assert.Equal(holiday.Id, stack.Peek()!.CategoryId);
    }
}
