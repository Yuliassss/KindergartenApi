using KindergartenApi.Models;
using KindergartenApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Route("api/groups")]
public sealed class GroupsController(GroupsService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<Group[]> List()
    {
        return service.List();
    }

    [HttpGet("{id:int}")]
    public ActionResult<Group> Get(int id)
    {
        return service.Get(id);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public ActionResult<Group> Create(GroupRequest request)
    {
        return service.Create(request);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public ActionResult<Group> Update(int id, GroupRequest request)
    {
        return service.Update(id, request);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        return service.Delete(id);
    }
}
