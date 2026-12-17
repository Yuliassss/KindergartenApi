using KindergartenApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(ReportsService service) : ControllerBase
{
    [HttpGet("children-with-groups")]
    public IActionResult ChildrenWithGroups()
    {
        return service.ChildrenWithGroups();
    }

    [HttpGet("groups/{id:int}/roster")]
    public IActionResult Roster(int id)
    {
        return service.Roster(id);
    }

    [HttpGet("occupancy")]
    public IActionResult Occupancy()
    {
        return service.Occupancy();
    }
}
