using System.Text.Json;
using Fiestack.Domain;
using Fiestack.Structures;

namespace Fiestack.Infrastructure;

public sealed class NavigationSession
{
    private const string StackKey = "nav-stack";
    private const string ClosedKey = "nav-closed";
    private readonly ISession _session;

    public NavigationSession(IHttpContextAccessor http)
    {
        _session = http.HttpContext!.Session;
    }

    public ScreenStack Load()
    {
        var json = _session.GetString(StackKey);
        if (string.IsNullOrEmpty(json)) return new ScreenStack();
        try
        {
            return ScreenStack.FromBottomFirst(JsonSerializer.Deserialize<Screen[]>(json));
        }
        catch (JsonException)
        {
            return new ScreenStack();
        }
    }

    public void Save(ScreenStack stack) => _session.SetString(StackKey, JsonSerializer.Serialize(stack.ToArrayBottomFirst()));

    public bool Closed
    {
        get => _session.GetString(ClosedKey) == "1";
        set
        {
            if (value) _session.SetString(ClosedKey, "1");
            else _session.Remove(ClosedKey);
        }
    }
}
