namespace KindergartenApi.Models;

public sealed record Child(int Id, string Name, DateOnly BirthDate, int GroupId)
{
    public int GetAge(DateOnly today)
    {
        var years = today.Year - BirthDate.Year;
        return BirthDate.AddYears(years) > today ? years - 1 : years;
    }
}
