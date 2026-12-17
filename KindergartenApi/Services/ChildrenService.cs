using KindergartenApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Services;

public sealed class ChildrenService(KindergartenStore store)
{
    public ActionResult<Child[]> List()
    {
        lock (KindergartenStore.Gate)
            return store.Children.ToArray();
    }

    public ActionResult<Child> Get(int id)
    {
        lock (KindergartenStore.Gate)
            return store.Children.Find(id) is { } child ? child : new NotFoundResult();
    }

    public ActionResult<Child> Create(ChildRequest request)
    {
        lock (KindergartenStore.Gate)
        {
            var error = CheckPlacement(request, excludedChildId: null);
            if (error is not null)
                return error;

            var child = new Child(0, request.Name.Trim(), request.BirthDate!.Value, request.GroupId);
            store.Children.Add(child);
            store.SaveChanges();
            return new CreatedAtActionResult(nameof(Get), "Children", new { id = child.Id }, child);
        }
    }

    public ActionResult<Child> Update(int id, ChildRequest request)
    {
        lock (KindergartenStore.Gate)
        {
            var existing = store.Children.Find(id);
            if (existing is null)
                return new NotFoundResult();

            var error = CheckPlacement(request, excludedChildId: id);
            if (error is not null)
                return error;

            var child = new Child(id, request.Name.Trim(), request.BirthDate!.Value, request.GroupId);
            store.Entry(existing).CurrentValues.SetValues(child);
            store.SaveChanges();
            return child;
        }
    }

    public IActionResult Delete(int id)
    {
        lock (KindergartenStore.Gate)
        {
            var child = store.Children.Find(id);
            if (child is null)
                return new NotFoundResult();

            store.Children.Remove(child);
            store.SaveChanges();
            return new NoContentResult();
        }
    }

    private ActionResult? CheckPlacement(ChildRequest request, int? excludedChildId)
    {
        var group = store.Groups.Find(request.GroupId);
        if (group is null)
            return new BadRequestObjectResult("Указанная группа не существует.");

        var today = KindergartenStore.Today;
        var child = new Child(0, request.Name, request.BirthDate!.Value, group.Id);
        if (child.BirthDate > today || !group.AcceptsAge(child.GetAge(today)))
            return new BadRequestObjectResult("Возраст ребёнка не подходит для выбранной группы.");

        var enrolled = store.Children.Count(c => c.GroupId == group.Id && c.Id != excludedChildId);
        return group.FreePlaces(enrolled) <= 0 ? new ConflictObjectResult("В группе нет свободных мест.") : null;
    }
}
