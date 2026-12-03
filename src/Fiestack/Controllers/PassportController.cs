using Fiestack.Domain;
using Fiestack.Infrastructure;
using Fiestack.Services;
using Microsoft.AspNetCore.Mvc;

namespace Fiestack.Controllers;

public sealed record PassportEntry(int Number, PassportStamp Stamp, Festival Festival);

public sealed class PassportModel
{
    public required PassportEntry[] Entries { get; init; }
}

[Route("passport")]
public sealed class PassportController : Controller
{
    private readonly FiestaService _svc;

    public PassportController(FiestaService svc) => _svc = svc;

    [HttpGet("")]
    public IActionResult Index()
    {
        var stamps = _svc.Passport(Visitor.Id(HttpContext));
        var entries = new List<PassportEntry>();
        foreach (var s in stamps)
            if (_svc.Catalog.FindFestival(s.FestivalId) is { } f) entries.Add(new PassportEntry(stamps.Length - entries.Count, s, f));
        return View(new PassportModel { Entries = entries.ToArray() });
    }

    [HttpPost("save/{id:int}")]
    public IActionResult Save(int id, string? returnUrl)
    {
        try
        {
            var outcome = _svc.Save(Visitor.Id(HttpContext), id);
            var name = _svc.Catalog.FindFestival(id)!.Name;
            TempData["Success"] = outcome == SaveOutcome.Added
                ? $"Salamat! {name} is now stamped in your Fiesta Passport."
                : $"{name} was already in your passport, so its stamp moved to the top.";
        }
        catch (FiestaException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    [HttpPost("remove/{id:int}")]
    public IActionResult Remove(int id, string? returnUrl)
    {
        var name = _svc.Catalog.FindFestival(id)?.Name ?? "That festival";
        if (_svc.Remove(Visitor.Id(HttpContext), id)) TempData["Success"] = $"{name} was removed from your passport.";
        else TempData["Error"] = $"{name} wasn’t in your passport.";
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/passport");
    }
}
