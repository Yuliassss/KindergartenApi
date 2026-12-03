namespace KindergartenApi.Models;

public sealed record Group(int Id, string Name, int MinAge, int MaxAge, int Capacity)
{
    public bool AcceptsAge(int age) => age >= MinAge && age <= MaxAge;

    public int FreePlaces(int enrolled) => Capacity - enrolled;
}
