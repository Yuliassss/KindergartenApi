using System.ComponentModel.DataAnnotations;

namespace KindergartenApi.Models;

public sealed record ChildRequest(
    [Required, StringLength(100)] string Name,
    [Required] DateOnly? BirthDate,
    [Range(1, int.MaxValue)] int GroupId);

public sealed record GroupRequest(
    [Required, StringLength(100)] string Name,
    [Range(3, 7)] int MinAge,
    [Range(3, 7)] int MaxAge,
    [Range(1, 100)] int Capacity);
