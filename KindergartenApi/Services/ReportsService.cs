using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Services;

public sealed class ReportsService(KindergartenStore store)
{
    public IActionResult ChildrenWithGroups()
    {
        lock (KindergartenStore.Gate)
        {
            var today = KindergartenStore.Today;
            var result = store.Children.ToArray().Join(
                store.Groups,
                child => child.GroupId,
                group => group.Id,
                (child, group) => new { child.Id, child.Name, Age = child.GetAge(today), GroupName = group.Name });
            return new OkObjectResult(result.ToArray());
        }
    }

    public IActionResult Roster(int id)
    {
        lock (KindergartenStore.Gate)
        {
            var group = store.Groups.Find(id);
            if (group is null)
                return new NotFoundResult();

            var today = KindergartenStore.Today;
            var children = store.Children.Where(c => c.GroupId == id).AsEnumerable()
                .Select(c => new { c.Id, c.Name, Age = c.GetAge(today) }).ToArray();
            return new OkObjectResult(new { Group = group, Children = children });
        }
    }

    public IActionResult Occupancy()
    {
        lock (KindergartenStore.Gate)
        {
            var result = store.Groups.ToArray().GroupJoin(
                store.Children,
                group => group.Id,
                child => child.GroupId,
                (group, children) => new { Group = group, Enrolled = children.Count() })
                .Select(row => new
                {
                    row.Group.Id,
                    row.Group.Name,
                    row.Group.Capacity,
                    row.Enrolled,
                    FreePlaces = row.Group.FreePlaces(row.Enrolled)
                });
            return new OkObjectResult(result.ToArray());
        }
    }
}
