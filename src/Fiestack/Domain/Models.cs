using System.Globalization;
using System.Text;

namespace Fiestack.Domain;

public sealed class Category
{
    public int Id { get; init; }
    public string Slug { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Icon { get; init; } = "sparkles";
    public int SortOrder { get; init; }
}

public sealed class Region
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public int SortOrder { get; init; }
}

public sealed class Festival
{
    public int Id { get; init; }
    public int CategoryId { get; init; }
    public int RegionId { get; init; }
    public string Name { get; init; } = "";
    public string Location { get; init; } = "";
    public int? MonthNo { get; init; }
    public string DateText { get; init; } = "";
    public string History { get; init; } = "";
    public string[] Highlights { get; init; } = Array.Empty<string>();
    public string WhyCelebrated { get; init; } = "";
    public string? ImagePath { get; init; }
    public string Source { get; init; } = "";
    public string VerificationStatus { get; init; } = Verification.Pending;
    public int SortOrder { get; init; }
    public string CategoryName { get; init; } = "";
    public string RegionName { get; init; } = "";
    public string Overview { get; init; } = "";
    public string[] Practical { get; init; } = Array.Empty<string>();
    public string[] DidYouKnow { get; init; } = Array.Empty<string>();
    public string SourceNote { get; init; } = "";
    public string StatusNote { get; init; } = "";
    public FestivalSource[] Sources { get; init; } = Array.Empty<FestivalSource>();
    public FestivalPhoto[] Photos { get; init; } = Array.Empty<FestivalPhoto>();

    public bool IsMovable => MonthNo is null;
    public string MonthName => Months.Name(MonthNo);
    public bool IsIncomplete => VerificationStatus is Verification.Incomplete or Verification.Limited;
    public bool IsSourced => VerificationStatus == Verification.Sourced;
    public FestivalPhoto? Photo => Photos.Length > 0 ? Photos[0] : null;

    public string WhenText =>
        MonthNo is null || string.Equals(DateText, MonthName, StringComparison.OrdinalIgnoreCase)
            ? DateText
            : $"{MonthName} · {DateText}";
}

public sealed class FestivalSource
{
    public int Id { get; init; }
    public int FestivalId { get; init; }
    public string Title { get; init; } = "";
    public string Publisher { get; init; } = "";
    public string Url { get; init; } = "";
}

public sealed class FestivalPhoto
{
    public int Id { get; init; }
    public int FestivalId { get; init; }
    public string Path { get; init; } = "";
    public string Caption { get; init; } = "";
    public string Author { get; init; } = "";
    public string License { get; init; } = "";
    public string LicenseUrl { get; init; } = "";
    public string FilePage { get; init; } = "";

    public string Credit => $"Photo: {Author}, {License} via Wikimedia Commons";
}

public static class Verification
{
    public const string Pending = "Pending verification";
    public const string Incomplete = "Incomplete, needs verification";
    public const string Verified = "Verified";
    public const string Sourced = "Sourced";
    public const string Limited = "Limited sources";
    public const string ConfirmLine = "Confirm details with NCCA (ncca.gov.ph) or TPB (tpb.gov.ph) before citing.";
    public const string DefaultSource = "Verify with NCCA (ncca.gov.ph) / TPB (tpb.gov.ph)";
    public const string ToVerify = "Details to be verified with NCCA/TPB.";
}

public enum ScreenKind
{
    Home = 0,
    Category = 1,
    Search = 2,
    Festival = 3,
}

public sealed record Screen
{
    public ScreenKind Kind { get; init; }
    public int? CategoryId { get; init; }
    public int? FestivalId { get; init; }
    public int? RegionId { get; init; }
    public int? Month { get; init; }
    public string? Query { get; init; }

    public static Screen Home() => new() { Kind = ScreenKind.Home };
    public static Screen ForCategory(int categoryId, int? regionId = null, int? month = null, string? query = null) =>
        new() { Kind = ScreenKind.Category, CategoryId = categoryId, RegionId = regionId, Month = month, Query = query };
    public static Screen ForSearch(string query) => new() { Kind = ScreenKind.Search, Query = query };
    public static Screen ForFestival(int festivalId) => new() { Kind = ScreenKind.Festival, FestivalId = festivalId };

    public bool HasFilters => RegionId != null || Month != null || !string.IsNullOrWhiteSpace(Query);
}

public sealed class PassportStamp
{
    public int SavedId { get; init; }
    public int FestivalId { get; init; }
    public string VisitorId { get; init; } = "";
    public DateTime SavedAt { get; init; }
}

public static class Months
{
    public const int Movable = 0;
    private static readonly string[] Names =
    {
        "Movable", "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    };

    public static string Name(int? month) => month is >= 1 and <= 12 ? Names[month.Value] : Names[0];
    public static string Short(int? month) => month is >= 1 and <= 12 ? Names[month.Value][..3] : "Movable";
    public static bool IsValidFilter(int month) => month >= Movable && month <= 12;
}

public static class TextFold
{
    public static string Fold(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var normalized = value.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (ch == '\'' || ch == '’' || ch == '-' || ch == '–') { sb.Append(' '); continue; }
            sb.Append(char.ToLowerInvariant(ch));
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
