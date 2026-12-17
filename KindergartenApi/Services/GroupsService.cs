using KindergartenApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Services;

public sealed class GroupsService(KindergartenStore store)
{
    public ActionResult<Group[]> List()
    {
        lock (KindergartenStore.Gate)
            return store.Groups.ToArray();
    }

    public ActionResult<Group> Get(int id)
    {
        lock (KindergartenStore.Gate)
            return store.Groups.Find(id) is { } group ? group : new NotFoundResult();
    }

    public ActionResult<Group> Create(GroupRequest request)
    {
        if (request.MinAge > request.MaxAge)
            return new BadRequestObjectResult("Минимальный возраст больше максимального.");

        lock (KindergartenStore.Gate)
        {
            var group = new Group(0, request.Name.Trim(), request.MinAge, request.MaxAge, request.Capacity);
            store.Groups.Add(group);
            store.SaveChanges();
            return new CreatedAtActionResult(nameof(Get), "Groups", new { id = group.Id }, group);
        }
    }

    public ActionResult<Group> Update(int id, GroupRequest request)
    {
        lock (KindergartenStore.Gate)
        {
            var existing = store.Groups.Find(id);
            if (existing is null)
                return new NotFoundResult();
            if (request.MinAge > request.MaxAge)
                return new BadRequestObjectResult("Минимальный возраст больше максимального.");

            var group = new Group(id, request.Name.Trim(), request.MinAge, request.MaxAge, request.Capacity);
            var children = store.Children.Where(c => c.GroupId == id).ToArray();
            var today = KindergartenStore.Today;
            if (group.FreePlaces(children.Length) < 0 ||
                children.Any(c => !group.AcceptsAge(c.GetAge(today))))
                return new ConflictObjectResult("Новые параметры не подходят уже зачисленным детям.");

            store.Entry(existing).CurrentValues.SetValues(group);
            store.SaveChanges();
            return group;
        }
    }

    public IActionResult Delete(int id)
    {
        lock (KindergartenStore.Gate)
        {
            if (store.Children.Any(c => c.GroupId == id))
                return new ConflictObjectResult("Сначала переведите детей в другую группу или удалите их записи.");

            var group = store.Groups.Find(id);
            if (group is null)
                return new NotFoundResult();

            store.Groups.Remove(group);
            store.SaveChanges();
            return new NoContentResult();
        }
    }
}
