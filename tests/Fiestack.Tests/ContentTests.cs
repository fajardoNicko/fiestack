using System.Runtime.CompilerServices;
using Fiestack.Data;
using Fiestack.Domain;
using Fiestack.Services;
using Microsoft.Data.Sqlite;

namespace Fiestack.Tests;

public sealed class ContentTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fiestack-content-" + Guid.NewGuid().ToString("N"));
    private readonly FiestackDb _db;
    private const string Visitor = "0123456789abcdef0123456789abcdef";

    public ContentTests()
    {
        _db = new FiestackDb(Path.Combine(_dir, "fiestack.db"));
        _db.EnsureCreated();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static string RepoRoot([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    private static string PhotoDir => Path.Combine(RepoRoot(), "src", "Fiestack", "wwwroot", "img", "festivals");

    private FiestaService NewService() => new(_db, () => new DateTime(2026, 12, 3, 10, 0, 0));

    [Fact]
    public void All_42_festivals_have_overview_highlights_and_sources()
    {
        var c = NewService().Catalog;
        Assert.Equal(42, c.Count);
        Assert.Equal(42, FestivalResearch.Entries.Length);
        Assert.All(c.Festivals, f =>
        {
            Assert.False(string.IsNullOrWhiteSpace(f.Overview), f.Name);
            Assert.False(string.IsNullOrWhiteSpace(f.History), f.Name);
            Assert.False(string.IsNullOrWhiteSpace(f.WhyCelebrated), f.Name);
            Assert.True(f.Highlights.Length >= 3, f.Name);
            Assert.NotEmpty(f.Practical);
            Assert.NotEmpty(f.Sources);
            Assert.All(f.Sources, s => Assert.StartsWith("https://", s.Url));
            Assert.Contains(f.VerificationStatus, new[] { Verification.Sourced, Verification.Limited });
            if (f.VerificationStatus == Verification.Limited) Assert.False(string.IsNullOrWhiteSpace(f.StatusNote), f.Name);
            else Assert.Equal("", f.StatusNote);
        });
        Assert.Equal(8, c.Festivals.Count(f => f.VerificationStatus == Verification.Limited));
        Assert.Equal("Sourced", c.Festivals.Single(f => f.Name == "Sinulog").VerificationStatus);
        Assert.Equal("Limited sources", c.Festivals.Single(f => f.Name == "Kabkaban").VerificationStatus);
        Assert.Contains("Peñafrancia", c.Festivals.Select(f => f.Name));
    }

    [Fact]
    public void Research_text_has_no_em_dashes_and_keeps_appendix_fields()
    {
        foreach (var e in FestivalResearch.Entries)
        {
            var all = string.Join(" ", new[] { e.Name, e.Overview, e.Why, e.SourceNote, e.LimitedNote }
                .Concat(e.History).Concat(e.Highlights).Concat(e.Practical).Concat(e.DidYouKnow)
                .Concat(e.Sources.SelectMany(s => new[] { s.Title, s.Publisher, s.Url })));
            Assert.DoesNotContain((char)0x2014, all);
        }
        var c = NewService().Catalog;
        var dalit = c.Festivals.Single(f => f.Name == "Dalit Festival");
        Assert.Equal("Sep 25", dalit.DateText);
        Assert.Contains("September 29", dalit.SourceNote);
        Assert.Equal("Region VII – Central Visayas", c.Festivals.Single(f => f.Name == "Sinulog").RegionName);
    }

    [Fact]
    public void Photo_credits_exist_for_every_bundled_photo()
    {
        var files = Directory.Exists(PhotoDir) ? Directory.GetFiles(PhotoDir).Select(Path.GetFileName).ToArray() : Array.Empty<string>();
        Assert.Equal(files.OrderBy(x => x), FestivalPhotos.All.Select(p => p.File).OrderBy(x => x));
        Assert.Equal(FestivalPhotos.All.Length, FestivalPhotos.All.Select(p => p.File).Distinct().Count());
        foreach (var p in FestivalPhotos.All)
        {
            Assert.True(new FileInfo(Path.Combine(PhotoDir, p.File)).Length >= 5 * 1024, p.File);
            Assert.False(string.IsNullOrWhiteSpace(p.Author), p.File);
            Assert.False(string.IsNullOrWhiteSpace(p.License), p.File);
            Assert.False(string.IsNullOrWhiteSpace(p.Caption), p.File);
            Assert.StartsWith("http", p.LicenseUrl);
            Assert.StartsWith("https://commons.wikimedia.org/wiki/File:", p.FilePage);
            Assert.Contains(p.Festival, FestivalResearch.Entries.Select(e => e.Name));
        }

        var c = NewService().Catalog;
        var shown = c.Festivals.SelectMany(f => f.Photos).ToArray();
        Assert.Equal(FestivalPhotos.All.Length, shown.Length);
        Assert.All(shown, p => Assert.Equal($"Photo: {p.Author}, {p.License} via Wikimedia Commons", p.Credit));
        Assert.All(c.Festivals.Where(f => f.Photos.Length > 0), f => Assert.Equal(f.Photos[0].Path, f.ImagePath));
        Assert.All(c.Festivals.Where(f => f.Photos.Length == 0), f => Assert.Null(f.ImagePath));
    }

    [Fact]
    public void Upgrade_of_an_existing_database_is_idempotent()
    {
        var legacyPath = Path.Combine(_dir, "legacy.db");
        var legacy = new FiestackDb(legacyPath);
        using (var conn = legacy.Open())
        using (var tx = conn.BeginTransaction())
        {
            FiestackDb.Exec(conn, tx, LegacySchema);
            Seed.Run(conn, tx);
            tx.Commit();
        }
        using (var conn = legacy.Open())
        {
            Assert.False(FiestackDb.HasColumn(conn, null, "festivals", "overview"));
            Assert.Equal(0, FiestackDb.Scalar<long>(conn, null, "SELECT COUNT(*) FROM sqlite_master WHERE name = 'festival_sources'"));
        }

        using (var conn = legacy.Open())
            FiestackDb.Exec(conn, null,
                """
                INSERT INTO saved_festivals (visitor_id, festival_id, saved_at, created_at, updated_at)
                SELECT $v, festival_id, '2026-12-01 09:00:00', '2026-12-01 09:00:00', '2026-12-01 09:00:00' FROM festivals WHERE name = 'Sinulog'
                """, ("$v", Visitor));

        legacy.EnsureCreated();
        var counts = Counts(legacy);
        legacy.EnsureCreated();
        legacy.EnsureCreated();
        Assert.Equal(counts, Counts(legacy));
        Assert.Equal(42L, counts.Festivals);
        Assert.Equal(FestivalResearch.Entries.Sum(e => e.Sources.Length), counts.Sources);
        Assert.Equal(FestivalPhotos.All.Length, counts.Photos);
        Assert.Equal(1L, counts.Saved);

        using (var conn = legacy.Open())
            Assert.Equal(ContentUpgrade.Version, ContentUpgrade.StoredVersion(conn, null));

        var after = new FiestaService(legacy).Catalog;
        Assert.All(after.Festivals, f => Assert.False(string.IsNullOrWhiteSpace(f.Overview)));
        Assert.Equal("Sinulog", after.FindFestival(Assert.Single(new FiestaService(legacy).Passport(Visitor)).FestivalId)!.Name);
        Assert.DoesNotContain(after.Festivals, f => f.VerificationStatus == Verification.Pending);
    }

    private sealed record TableCounts(long Festivals, long Sources, long Photos, long Saved, long Meta);

    private static TableCounts Counts(FiestackDb db)
    {
        using var conn = db.Open();
        long N(string table) => FiestackDb.Scalar<long>(conn, null, $"SELECT COUNT(*) FROM {table}");
        return new TableCounts(N("festivals"), N("festival_sources"), N("festival_photos"), N("saved_festivals"), N("app_meta"));
    }

    private const string LegacySchema = """
        CREATE TABLE categories (
            category_id INTEGER PRIMARY KEY AUTOINCREMENT, slug TEXT NOT NULL UNIQUE, name TEXT NOT NULL UNIQUE,
            description TEXT NOT NULL DEFAULT '', icon TEXT NOT NULL DEFAULT 'sparkles', sort_order INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL, updated_at TEXT NOT NULL);
        CREATE TABLE regions (
            region_id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL UNIQUE, sort_order INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL, updated_at TEXT NOT NULL);
        CREATE TABLE festivals (
            festival_id INTEGER PRIMARY KEY AUTOINCREMENT,
            category_id INTEGER NOT NULL REFERENCES categories(category_id),
            region_id INTEGER NOT NULL REFERENCES regions(region_id),
            name TEXT NOT NULL, city_province TEXT NOT NULL,
            month_no INTEGER NULL CHECK (month_no IS NULL OR month_no BETWEEN 1 AND 12),
            date_text TEXT NOT NULL, history TEXT NOT NULL DEFAULT '', highlights TEXT NOT NULL DEFAULT '',
            why_celebrated TEXT NOT NULL DEFAULT '', image_path TEXT NULL, source TEXT NOT NULL,
            verification_status TEXT NOT NULL DEFAULT 'Pending verification', sort_order INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL, updated_at TEXT NOT NULL, UNIQUE (category_id, name));
        CREATE TABLE saved_festivals (
            saved_id INTEGER PRIMARY KEY AUTOINCREMENT, visitor_id TEXT NOT NULL,
            festival_id INTEGER NOT NULL REFERENCES festivals(festival_id) ON DELETE CASCADE,
            saved_at TEXT NOT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL, UNIQUE (visitor_id, festival_id));
        """;
}
