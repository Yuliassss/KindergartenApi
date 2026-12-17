namespace KindergartenApi.Models;

public sealed record UserAccount(string Username, string Role, string PasswordHash);
