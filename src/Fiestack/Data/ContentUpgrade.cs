using Fiestack.Domain;
using Microsoft.Data.Sqlite;

namespace Fiestack.Data;

public static class ContentUpgrade
{
    public const string VersionKey = "festival_content_version";
    public const int Version = 2;
    public const string PhotoFolder = "/img/festivals/";

    public static int StoredVersion(SqliteConnection conn, SqliteTransaction? tx) =>
        (int)FiestackDb.Scalar<long>(conn, tx, "SELECT CAST(meta_value AS INTEGER) FROM app_meta WHERE meta_key = $k", ("$k", VersionKey));

    public static bool Apply(SqliteConnection conn, SqliteTransaction tx)
    {
        if (StoredVersion(conn, tx) >= Version) return false;
        var now = FiestackDb.Now();
        foreach (var e in FestivalResearch.Entries)
        {
            long id = FiestackDb.Scalar<long>(conn, tx, "SELECT festival_id FROM festivals WHERE name = $n ORDER BY festival_id LIMIT 1", ("$n", e.Name));
            if (id == 0) continue;
            var photos = FestivalPhotos.For(e.Name);
            bool limited = string.Equals(e.Confidence, "low", StringComparison.OrdinalIgnoreCase);
            FiestackDb.Exec(conn, tx,
                """
                UPDATE festivals
                SET overview = $o, history = $h, highlights = $hl, why_celebrated = $w, practical = $p, did_you_know = $d,
                    source_note = $sn, status_note = $st, verification_status = $v, image_path = $img, updated_at = $t
                WHERE festival_id = $id
                """,
                ("$o", e.Overview), ("$h", string.Join(" ", e.History)), ("$hl", string.Join("\n", e.Highlights)), ("$w", e.Why),
                ("$p", string.Join("\n", e.Practical)), ("$d", string.Join("\n", e.DidYouKnow)), ("$sn", e.SourceNote),
                ("$st", limited ? e.LimitedNote : ""), ("$v", limited ? Verification.Limited : Verification.Sourced),
                ("$img", photos.Length > 0 ? PhotoFolder + photos[0].File : null), ("$t", now), ("$id", id));

            FiestackDb.Exec(conn, tx, "DELETE FROM festival_sources WHERE festival_id = $id", ("$id", id));
            for (int i = 0; i < e.Sources.Length; i++)
            {
                var s = e.Sources[i];
                FiestackDb.Exec(conn, tx,
                    "INSERT INTO festival_sources (festival_id, sort_order, title, publisher, url, created_at, updated_at) VALUES ($id, $o, $ti, $pu, $u, $t, $t)",
                    ("$id", id), ("$o", i + 1), ("$ti", s.Title), ("$pu", s.Publisher), ("$u", s.Url), ("$t", now));
            }

            FiestackDb.Exec(conn, tx, "DELETE FROM festival_photos WHERE festival_id = $id", ("$id", id));
            for (int i = 0; i < photos.Length; i++)
            {
                var ph = photos[i];
                FiestackDb.Exec(conn, tx,
                    """
                    INSERT INTO festival_photos (festival_id, sort_order, file_name, caption, author, license, license_url, file_page, created_at, updated_at)
                    VALUES ($id, $o, $f, $c, $a, $l, $lu, $fp, $t, $t)
                    """,
                    ("$id", id), ("$o", i + 1), ("$f", ph.File), ("$c", ph.Caption), ("$a", ph.Author), ("$l", ph.License),
                    ("$lu", ph.LicenseUrl), ("$fp", ph.FilePage), ("$t", now));
            }
        }
        FiestackDb.Exec(conn, tx,
            """
            INSERT INTO app_meta (meta_key, meta_value, created_at, updated_at) VALUES ($k, $v, $t, $t)
            ON CONFLICT(meta_key) DO UPDATE SET meta_value = excluded.meta_value, updated_at = excluded.updated_at
            """,
            ("$k", VersionKey), ("$v", Version.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("$t", now));
        return true;
    }
}
