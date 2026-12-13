namespace RpgSim.Simulation.Decisions;

/// <summary>Every action figures can take, by id. Kind files may only list ids found here.</summary>
public static class ActionCatalog
{
    private static readonly FigureAction[] _all =
        [new StayHomeAction(), new GoHomeAction(), new VisitAction(), new ExploreAction(), new MoveHomeAction(), new MoveLairAction(), new RaidAction(), new HuntAction()];

    /// <summary>All actions. A figure is offered them in the order its kind lists them, which settles exact ties.</summary>
    public static IReadOnlyList<FigureAction> All => _all;

    /// <summary>The action with id <paramref name="id"/>, if there is one.</summary>
    public static FigureAction? Find(string id) => _all.FirstOrDefault(action => action.Id == id);
}
