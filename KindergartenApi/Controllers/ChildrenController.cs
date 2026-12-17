using KindergartenApi.Models;
using KindergartenApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Route("api/children")]
public sealed class ChildrenController(ChildrenService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<Child[]> List()
    {
        return service.List();
    }

    [HttpGet("{id:int}")]
    public ActionResult<Child> Get(int id)
    {
        return service.Get(id);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public ActionResult<Child> Create(ChildRequest request)
    {
        return service.Create(request);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public ActionResult<Child> Update(int id, ChildRequest request)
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
