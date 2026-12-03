using System.Globalization;
using System.Text.RegularExpressions;
using Fiestack.Data;
using Fiestack.Domain;
using Fiestack.Structures;

namespace Fiestack.Services;

public sealed class FiestaException : Exception
{
    public FiestaException(string message) : base(message) { }
}

public enum SaveOutcome
{
    Added,
    MovedToTop,
}

public sealed partial class FiestaService
{
    private const string StampFormat = "yyyy-MM-dd HH:mm:ss";
    private readonly FiestackDb _db;
    private readonly Func<DateTime> _clock;
    private readonly object _sync = new();
    private readonly Dictionary<string, PassportStack> _passports = new(StringComparer.Ordinal);

    public FestivalCatalog Catalog { get; private set; } = FestivalCatalog.Empty;

    public FiestaService(FiestackDb db, Func<DateTime>? clock = null)
    {
        _db = db;
        _clock = clock ?? (() => DateTime.Now);
        Load();
    }

    public DateTime Today => _clock();

    [GeneratedRegex("^[a-f0-9]{32}$")]
    private static partial Regex VisitorPattern();

    public static bool IsValidVisitorId(string? visitorId) => visitorId != null && VisitorPattern().IsMatch(visitorId);

    public void Load()
    {
        lock (_sync)
        {
            using var conn = _db.Open();
            var categories = new List<Category>();
            using (var cmd = FiestackDb.Command(conn, null, "SELECT category_id, slug, name, description, icon, sort_order FROM categories ORDER BY sort_order, category_id"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    categories.Add(new Category { Id = r.GetInt32(0), Slug = r.GetString(1), Name = r.GetString(2), Description = r.GetString(3), Icon = r.GetString(4), SortOrder = r.GetInt32(5) });

            var regions = new List<Region>();
            using (var cmd = FiestackDb.Command(conn, null, "SELECT region_id, name, sort_order FROM regions ORDER BY sort_order, region_id"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    regions.Add(new Region { Id = r.GetInt32(0), Name = r.GetString(1), SortOrder = r.GetInt32(2) });

            var festivals = new List<Festival>();
            using (var cmd = FiestackDb.Command(conn, null,
                """
                SELECT f.festival_id, f.category_id, f.region_id, f.name, f.city_province, f.month_no, f.date_text, f.history,
                       f.highlights, f.why_celebrated, f.image_path, f.source, f.verification_status, f.sort_order, c.name, r.name
                FROM festivals f
                JOIN categories c ON c.category_id = f.category_id
                JOIN regions r ON r.region_id = f.region_id
                ORDER BY c.sort_order, f.sort_order, f.festival_id
                """))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    festivals.Add(new Festival
                    {
                        Id = r.GetInt32(0), CategoryId = r.GetInt32(1), RegionId = r.GetInt32(2), Name = r.GetString(3),
                        Location = r.GetString(4), MonthNo = r.IsDBNull(5) ? null : r.GetInt32(5), DateText = r.GetString(6),
                        History = r.GetString(7),
                        Highlights = r.GetString(8).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                        WhyCelebrated = r.GetString(9), ImagePath = r.IsDBNull(10) ? null : r.GetString(10), Source = r.GetString(11),
                        VerificationStatus = r.GetString(12), SortOrder = r.GetInt32(13), CategoryName = r.GetString(14), RegionName = r.GetString(15),
                    });

            Catalog = new FestivalCatalog(categories.ToArray(), regions.ToArray(), festivals.ToArray());

            _passports.Clear();
            using (var cmd = FiestackDb.Command(conn, null, "SELECT saved_id, visitor_id, festival_id, saved_at FROM saved_festivals ORDER BY saved_id"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    var stamp = new PassportStamp
                    {
                        SavedId = r.GetInt32(0), VisitorId = r.GetString(1), FestivalId = r.GetInt32(2),
                        SavedAt = DateTime.ParseExact(r.GetString(3), StampFormat, CultureInfo.InvariantCulture),
                    };
                    PassportOf(stamp.VisitorId).Push(stamp);
                }
        }
    }

    private PassportStack PassportOf(string visitorId)
    {
        if (!_passports.TryGetValue(visitorId, out var stack)) _passports[visitorId] = stack = new PassportStack();
        return stack;
    }

    public PassportStamp[] Passport(string visitorId)
    {
        lock (_sync)
            return _passports.TryGetValue(visitorId, out var stack) ? stack.ToArrayTopFirst() : Array.Empty<PassportStamp>();
    }

    public int PassportCount(string visitorId)
    {
        lock (_sync)
            return _passports.TryGetValue(visitorId, out var stack) ? stack.Count : 0;
    }

    public bool IsSaved(string visitorId, int festivalId)
    {
        lock (_sync)
            return _passports.TryGetValue(visitorId, out var stack) && stack.Contains(festivalId);
    }

    public SaveOutcome Save(string visitorId, int festivalId)
    {
        if (!IsValidVisitorId(visitorId)) throw new FiestaException("We couldn’t recognize your passport. Please enable cookies and try again.");
        if (Catalog.FindFestival(festivalId) == null) throw new FiestaException("That festival isn’t in the list.");
        lock (_sync)
        {
            var now = _clock().ToString(StampFormat, CultureInfo.InvariantCulture);
            using var conn = _db.Open();
            using var tx = conn.BeginTransaction();
            int removed = FiestackDb.Exec(conn, tx, "DELETE FROM saved_festivals WHERE visitor_id = $v AND festival_id = $f", ("$v", visitorId), ("$f", festivalId));
            FiestackDb.Exec(conn, tx,
                "INSERT INTO saved_festivals (visitor_id, festival_id, saved_at, created_at, updated_at) VALUES ($v, $f, $t, $t, $t)",
                ("$v", visitorId), ("$f", festivalId), ("$t", now));
            int savedId = (int)FiestackDb.Scalar<long>(conn, tx, "SELECT last_insert_rowid()");
            tx.Commit();

            var stamp = new PassportStamp
            {
                SavedId = savedId, VisitorId = visitorId, FestivalId = festivalId,
                SavedAt = DateTime.ParseExact(now, StampFormat, CultureInfo.InvariantCulture),
            };
            bool moved = PassportOf(visitorId).PushOrMoveToTop(stamp);
            return moved || removed > 0 ? SaveOutcome.MovedToTop : SaveOutcome.Added;
        }
    }

    public bool Remove(string visitorId, int festivalId)
    {
        if (!IsValidVisitorId(visitorId)) return false;
        lock (_sync)
        {
            using var conn = _db.Open();
            using var tx = conn.BeginTransaction();
            int removed = FiestackDb.Exec(conn, tx, "DELETE FROM saved_festivals WHERE visitor_id = $v AND festival_id = $f", ("$v", visitorId), ("$f", festivalId));
            tx.Commit();
            var stamp = _passports.TryGetValue(visitorId, out var stack) ? stack.Remove(festivalId) : null;
            return removed > 0 || stamp != null;
        }
    }
}
