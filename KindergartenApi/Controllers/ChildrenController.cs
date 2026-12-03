using KindergartenApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Controllers;

[ApiController]
[Route("api/children")]
public sealed class ChildrenController(KindergartenStore store) : ControllerBase
{
    [HttpGet]
    public ActionResult<Child[]> List()
    {
        lock (store.Gate)
            return store.Children.Values.ToArray();
    }

    [HttpGet("{id:int}")]
    public ActionResult<Child> Get(int id)
    {
        lock (store.Gate)
            return store.Children.TryGetValue(id, out var child) ? child : NotFound();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public ActionResult<Child> Create(ChildRequest request)
    {
        lock (store.Gate)
        {
            var error = CheckPlacement(request, excludedChildId: null);
            if (error is not null)
                return error;

            var child = new Child(store.NextChildId(), request.Name.Trim(), request.BirthDate!.Value, request.GroupId);
            store.Children.Add(child.Id, child);
            return CreatedAtAction(nameof(Get), new { id = child.Id }, child);
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public ActionResult<Child> Update(int id, ChildRequest request)
    {
        lock (store.Gate)
        {
            if (!store.Children.ContainsKey(id))
                return NotFound();

            var error = CheckPlacement(request, excludedChildId: id);
            if (error is not null)
                return error;

            var child = new Child(id, request.Name.Trim(), request.BirthDate!.Value, request.GroupId);
            store.Children[id] = child;
            return child;
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Delete(int id)
    {
        lock (store.Gate)
            return store.Children.Remove(id) ? NoContent() : NotFound();
    }

    private ActionResult? CheckPlacement(ChildRequest request, int? excludedChildId)
    {
        if (!store.Groups.TryGetValue(request.GroupId, out var group))
            return BadRequest("Указанная группа не существует.");

        var today = KindergartenStore.Today;
        var child = new Child(0, request.Name, request.BirthDate!.Value, group.Id);
        if (child.BirthDate > today || !group.AcceptsAge(child.GetAge(today)))
            return BadRequest("Возраст ребёнка не подходит для выбранной группы.");

        var enrolled = store.Children.Values.Count(c => c.GroupId == group.Id && c.Id != excludedChildId);
        return group.FreePlaces(enrolled) <= 0 ? Conflict("В группе нет свободных мест.") : null;
    }
}
