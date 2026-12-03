using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(KindergartenStore store) : ControllerBase
{
    [HttpGet("children-with-groups")]
    public IActionResult ChildrenWithGroups()
    {
        lock (store.Gate)
        {
            var today = KindergartenStore.Today;
            var result = store.Children.Values.Join(
                store.Groups.Values,
                child => child.GroupId,
                group => group.Id,
                (child, group) => new { child.Id, child.Name, Age = child.GetAge(today), GroupName = group.Name });
            return Ok(result.ToArray());
        }
    }

    [HttpGet("groups/{id:int}/roster")]
    public IActionResult Roster(int id)
    {
        lock (store.Gate)
        {
            if (!store.Groups.TryGetValue(id, out var group))
                return NotFound();

            var today = KindergartenStore.Today;
            var children = store.Children.Values.Where(c => c.GroupId == id)
                .Select(c => new { c.Id, c.Name, Age = c.GetAge(today) }).ToArray();
            return Ok(new { Group = group, Children = children });
        }
    }

    [HttpGet("occupancy")]
    public IActionResult Occupancy()
    {
        lock (store.Gate)
        {
            var result = store.Groups.Values.GroupJoin(
                store.Children.Values,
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
            return Ok(result.ToArray());
        }
    }
}
