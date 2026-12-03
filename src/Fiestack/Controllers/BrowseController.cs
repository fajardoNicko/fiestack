using Fiestack.Domain;
using Fiestack.Infrastructure;
using Fiestack.Services;
using Fiestack.Structures;
using Microsoft.AspNetCore.Mvc;

namespace Fiestack.Controllers;

public abstract class ScreenModel
{
    public required Crumb[] Crumbs { get; init; }
    public int Depth => Crumbs.Length;
}

public sealed record CategoryTile(Category Category, int Count);
public sealed record RegionChip(Region Region, int Count);
public sealed record MonthChip(int Month, int Count);

public sealed class HomeModel : ScreenModel
{
    public required CategoryTile[] Tiles { get; init; }
    public required Festival[] ThisMonth { get; init; }
    public required DateTime Today { get; init; }
    public int Total { get; init; }
}

public sealed class CategoryModel : ScreenModel
{
    public required Category Category { get; init; }
    public required Screen Screen { get; init; }
    public required Festival[] Festivals { get; init; }
    public required RegionChip[] Regions { get; init; }
    public required MonthChip[] Months { get; init; }
    public int Total { get; init; }
    public Region? ActiveRegion { get; init; }
}

public sealed class HowItWorksModel : ScreenModel
{
    public bool Closed { get; init; }
    public required string[] Saved { get; init; }
}

public sealed record PhotoCredit(Festival Festival, FestivalPhoto Photo);

public sealed class CreditsModel
{
    public required PhotoCredit[] Photos { get; init; }
    public int FestivalCount { get; init; }
}

public sealed class SearchModel : ScreenModel
{
    public required string Query { get; init; }
    public required Festival[] Results { get; init; }
}

public sealed class SummaryModel : ScreenModel
{
    public required Festival Festival { get; init; }
    public required Category Category { get; init; }
    public required Festival Previous { get; init; }
    public required Festival Next { get; init; }
    public int Position { get; init; }
    public int Total { get; init; }
    public bool IsSaved { get; init; }
}

[Route("")]
public sealed class BrowseController : Controller
{
    private readonly FiestaService _svc;
    private readonly NavigationSession _nav;

    public BrowseController(FiestaService svc, NavigationSession nav)
    {
        _svc = svc;
        _nav = nav;
    }

    private FestivalCatalog Catalog => _svc.Catalog;

    [HttpGet("")]
    public IActionResult Index()
    {
        var stack = _nav.Load();
        if (stack.IsEmpty())
        {
            if (_nav.Closed) return View("Closed");
            Navigator.Open(stack);
            _nav.Save(stack);
        }

        var top = stack.Peek()!;
        var crumbs = Navigator.Breadcrumb(stack, Catalog);
        switch (top.Kind)
        {
            case ScreenKind.Category when Catalog.FindCategory(top.CategoryId ?? 0) is { } category:
                return View("Category", BuildCategory(category, top, crumbs));
            case ScreenKind.Search when !string.IsNullOrWhiteSpace(top.Query):
                return View("Search", new SearchModel { Crumbs = crumbs, Query = top.Query!, Results = Catalog.Search(top.Query!) });
            case ScreenKind.Festival when Catalog.FindFestival(top.FestivalId ?? 0) is { } festival:
                return View("Summary", BuildSummary(festival, crumbs));
            case ScreenKind.Home:
                return View("Home", BuildHome(crumbs));
            default:
                stack.Pop();
                _nav.Save(stack);
                return Redirect("/");
        }
    }

    private HomeModel BuildHome(Crumb[] crumbs)
    {
        var today = _svc.Today;
        var tiles = Array.ConvertAll(Catalog.Categories, c => new CategoryTile(c, Catalog.CountInCategory(c.Id)));
        return new HomeModel { Crumbs = crumbs, Tiles = tiles, ThisMonth = Catalog.HappeningIn(today.Month), Today = today, Total = Catalog.Count };
    }

    private CategoryModel BuildCategory(Category category, Screen screen, Crumb[] crumbs)
    {
        var all = Catalog.InCategory(category.Id);
        var regions = new List<RegionChip>();
        foreach (var r in Catalog.Regions)
        {
            int n = Array.FindAll(all, f => f.RegionId == r.Id).Length;
            if (n > 0) regions.Add(new RegionChip(r, n));
        }
        var months = new List<MonthChip>();
        for (int m = 1; m <= 12; m++)
        {
            int n = Array.FindAll(all, f => f.MonthNo == m).Length;
            if (n > 0) months.Add(new MonthChip(m, n));
        }
        int movable = Array.FindAll(all, f => f.MonthNo == null).Length;
        if (movable > 0) months.Add(new MonthChip(Domain.Months.Movable, movable));

        return new CategoryModel
        {
            Crumbs = crumbs, Category = category, Screen = screen, Total = all.Length,
            Festivals = Catalog.Filter(category.Id, screen.RegionId, screen.Month, screen.Query),
            Regions = regions.ToArray(), Months = months.ToArray(),
            ActiveRegion = screen.RegionId is int rid ? Catalog.FindRegion(rid) : null,
        };
    }

    private SummaryModel BuildSummary(Festival festival, Crumb[] crumbs) => new()
    {
        Crumbs = crumbs,
        Festival = festival,
        Category = Catalog.FindCategory(festival.CategoryId)!,
        Previous = Catalog.Neighbor(festival.Id, -1)!,
        Next = Catalog.Neighbor(festival.Id, +1)!,
        Position = Catalog.PositionInCategory(festival.Id) + 1,
        Total = Catalog.CountInCategory(festival.CategoryId),
        IsSaved = IsSaved(festival.Id),
    };

    private bool IsSaved(int festivalId) => _svc.IsSaved(Visitor.Id(HttpContext), festivalId);

    private IActionResult Change(Action<ScreenStack> change)
    {
        var stack = _nav.Load();
        try
        {
            change(stack);
            _nav.Closed = false;
        }
        catch (NavigationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (ArgumentOutOfRangeException)
        {
            TempData["Error"] = "That step is no longer in your trail. Here’s where you are now.";
        }
        _nav.Save(stack);
        return Redirect("/");
    }

    [HttpPost("start")]
    public IActionResult Start()
    {
        var stack = new ScreenStack();
        Navigator.Open(stack);
        _nav.Closed = false;
        _nav.Save(stack);
        TempData["Success"] = "Mabuhay! Fiestack is open again. Pick a category to begin.";
        return Redirect("/");
    }

    [HttpPost("open/category/{id:int}")]
    public IActionResult OpenCategory(int id) => Change(s => Navigator.OpenCategory(s, Catalog, id));

    [HttpPost("open/festival/{id:int}")]
    public IActionResult OpenFestival(int id) => Change(s => Navigator.OpenFestival(s, Catalog, id));

    [HttpPost("back")]
    public IActionResult Back()
    {
        var stack = _nav.Load();
        bool closed = Navigator.Back(stack);
        _nav.Save(stack);
        if (closed)
        {
            _nav.Closed = true;
            TempData["Info"] = "Fiestack closed. Salamat sa pagbisita!";
        }
        return Redirect("/");
    }

    [HttpGet("how-it-works")]
    public IActionResult HowItWorks()
    {
        var stack = _nav.Load();
        var visitor = Visitor.Id(HttpContext);
        var saved = Array.ConvertAll(_svc.Passport(visitor), s => Catalog.FindFestival(s.FestivalId)?.Name ?? "Festival");
        return View(new HowItWorksModel { Crumbs = Navigator.Breadcrumb(stack, Catalog), Closed = _nav.Closed && stack.IsEmpty(), Saved = saved });
    }

    [HttpGet("credits")]
    public IActionResult Credits()
    {
        var photos = new List<PhotoCredit>();
        foreach (var f in Catalog.Festivals)
            foreach (var p in f.Photos) photos.Add(new PhotoCredit(f, p));
        return View(new CreditsModel { Photos = photos.ToArray(), FestivalCount = Catalog.Festivals.Count(f => f.Photos.Length > 0) });
    }

    [HttpGet("go/category/{id:int}")]
    public IActionResult GoCategory(int id) => Catalog.FindCategory(id) == null ? NotFound() : OpenCategory(id);

    [HttpGet("go/festival/{id:int}")]
    public IActionResult GoFestival(int id) => Catalog.FindFestival(id) == null ? NotFound() : OpenFestival(id);

    [HttpPost("crumb/{level:int}")]
    public IActionResult Crumb(int level) => Change(s => Navigator.JumpTo(s, level));

    [HttpPost("next")]
    public IActionResult Next() => Change(s => Navigator.Step(s, Catalog, +1));

    [HttpPost("previous")]
    public IActionResult Previous() => Change(s => Navigator.Step(s, Catalog, -1));

    [HttpPost("search")]
    public IActionResult Search(string? q) => Change(s => Navigator.Search(s, q));

    [HttpGet("filter")]
    public IActionResult Filter(int? region, int? month, string? q) => Change(s => Navigator.Filter(s, Catalog, region, month, q));
}

[IgnoreAntiforgeryToken]
public sealed class ErrorController : Controller
{
    [Route("error/{code:int?}")]
    public IActionResult Index(int? code)
    {
        Response.StatusCode = code ?? 500;
        ViewData["Code"] = code ?? 500;
        return View("~/Views/Shared/Error.cshtml");
    }
}
