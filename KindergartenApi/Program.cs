using KindergartenApi;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<KindergartenStore>();
builder.Services.AddAuthentication("DemoBearer")
    .AddScheme<AuthenticationSchemeOptions, DemoBearerHandler>("DemoBearer", _ => { });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
