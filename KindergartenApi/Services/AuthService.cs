using System.Security.Cryptography;
using KindergartenApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace KindergartenApi.Services;

public sealed record LoginRequest(string Username, string Password);
public sealed record LoginResponse(string Token, string Role, DateTimeOffset ExpiresAt);

public sealed class AuthService(IServiceScopeFactory scopeFactory)
{
    private sealed record Session(string Username, string Role, DateTimeOffset ExpiresAt);

    private readonly PasswordHasher<UserAccount> hasher = new();
    private readonly Dictionary<string, Session> sessions = new();
    private readonly object gate = new();

    public ActionResult<LoginResponse> Login(LoginRequest request)
    {
        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<KindergartenStore>();
        var user = store.Users.Find(request.Username);
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return new UnauthorizedObjectResult(new { message = "Неверный логин или пароль." });

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddHours(2);
        lock (gate)
        {
            foreach (var expired in sessions.Where(item => item.Value.ExpiresAt <= now).Select(item => item.Key).ToArray())
                sessions.Remove(expired);

            sessions.Add(token, new Session(user.Username, user.Role, expiresAt));
        }

        return new LoginResponse(token, user.Role, expiresAt);
    }

    public (string Username, string Role)? ValidateToken(string token)
    {
        lock (gate)
        {
            if (sessions.TryGetValue(token, out var session) && session.ExpiresAt > DateTimeOffset.UtcNow)
                return (session.Username, session.Role);
        }

        return null;
    }

}
