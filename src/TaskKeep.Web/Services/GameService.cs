using TaskKeep.Core.Kingdom;

namespace TaskKeep.Web.Services;

// Holds the one game that every page shares.
public class GameService
{
    public Town? Town { get; private set; }

    public bool HasTown => Town is not null;

    public void StartNewGame(string rulerName, RulerTitle title, string townName)
    {
        var ruler = new Ruler(rulerName, title);
        Town = new Town(townName, ruler);
    }
}