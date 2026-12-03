using KindergartenApi.Models;

namespace KindergartenApi;

public sealed class KindergartenStore
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    internal object Gate { get; } = new();
    internal Dictionary<int, Group> Groups { get; } = new()
    {
        [1] = new(1, "Солнышко", 3, 5, 12),
        [2] = new(2, "Радуга", 5, 7, 15)
    };
    internal Dictionary<int, Child> Children { get; } = new()
    {
        [1] = new(1, "Аня", Today.AddYears(-4), 1),
        [2] = new(2, "Миша", Today.AddYears(-6), 2)
    };

    private int _childId = 2;
    private int _groupId = 2;

    internal int NextChildId() => ++_childId;
    internal int NextGroupId() => ++_groupId;
}
