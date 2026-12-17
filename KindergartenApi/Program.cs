using KindergartenApi;
using KindergartenApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddScoped<ChildrenService>();
builder.Services.AddScoped<GroupsService>();
builder.Services.AddScoped<ReportsService>();
var databaseRoot = File.Exists(Path.Combine(builder.Environment.ContentRootPath, "KindergartenApi.csproj"))
    ? builder.Environment.ContentRootPath
    : AppContext.BaseDirectory;
var connectionString = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Kindergarten") ?? "Data Source=Data/kindergarten.db")
{
    ForeignKeys = true,
    DefaultTimeout = 5
};
connectionString.DataSource = Path.GetFullPath(connectionString.DataSource, databaseRoot);
builder.Services.AddDbContext<KindergartenStore>(options => options.UseSqlite(connectionString.ToString()));
builder.Services.AddAuthentication("DemoBearer")
    .AddScheme<AuthenticationSchemeOptions, DemoBearerHandler>("DemoBearer", _ => { });
builder.Services.AddAuthorization();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    Directory.CreateDirectory(Path.GetDirectoryName(connectionString.DataSource)!);
    var database = scope.ServiceProvider.GetRequiredService<KindergartenStore>().Database;
    if (database.GetPendingMigrations().Any())
        database.Migrate();
}
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception exception) when (!context.Response.HasStarted &&
        exception.GetBaseException() is SqliteException { SqliteErrorCode: 5 or 6 })
    {
        await Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "База SQLite занята",
            detail: "Завершите редактирование в DB Browser for SQLite и повторите запрос.")
            .ExecuteAsync(context);
    }
});
var hasClient = app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists;
if (hasClient)
    app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
if (hasClient)
{
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}
app.Run();
