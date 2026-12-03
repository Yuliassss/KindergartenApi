using KindergartenApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Route("api/groups")]
public sealed class GroupsController(KindergartenStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<Group[]> List()
    {
        lock (store.Gate)
            return store.Groups.Values.ToArray();
    }

    [HttpGet("{id:int}")]
    public ActionResult<Group> Get(int id)
    {
        lock (store.Gate)
            return store.Groups.TryGetValue(id, out var group) ? group : NotFound();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public ActionResult<Group> Create(GroupRequest request)
    {
        if (request.MinAge > request.MaxAge)
            return BadRequest("Минимальный возраст больше максимального.");

        lock (store.Gate)
        {
            var group = new Group(store.NextGroupId(), request.Name.Trim(), request.MinAge, request.MaxAge, request.Capacity);
            store.Groups.Add(group.Id, group);
            return CreatedAtAction(nameof(Get), new { id = group.Id }, group);
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public ActionResult<Group> Update(int id, GroupRequest request)
    {
        lock (store.Gate)
        {
            if (!store.Groups.ContainsKey(id))
                return NotFound();
            if (request.MinAge > request.MaxAge)
                return BadRequest("Минимальный возраст больше максимального.");

            var group = new Group(id, request.Name.Trim(), request.MinAge, request.MaxAge, request.Capacity);
            var children = store.Children.Values.Where(c => c.GroupId == id).ToArray();
            var today = KindergartenStore.Today;
            if (group.FreePlaces(children.Length) < 0 ||
                children.Any(c => !group.AcceptsAge(c.GetAge(today))))
                return Conflict("Новые параметры не подходят уже зачисленным детям.");

            store.Groups[id] = group;
            return group;
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        lock (store.Gate)
        {
            if (store.Children.Values.Any(c => c.GroupId == id))
                return Conflict("Сначала переведите детей в другую группу или удалите их записи.");

            return store.Groups.Remove(id) ? NoContent() : NotFound();
        }
    }
}
