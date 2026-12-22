using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Endpoints;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddAppServices();
builder.Services.AddSignalRServices();
builder.Services.AddPushNotifications(builder.Configuration);
builder.Services.AddSwagger();
builder.Services.AddFrontendCors(builder.Configuration);

var app = builder.Build();

if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("DefaultConnection")))
    throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection before starting the backend.");

var jwtKey = app.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Set Jwt__Key to at least 32 UTF-8 bytes before starting the backend.");

app.RunMigrations();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(CorsExtensions.FrontendPolicy);

if (!app.Configuration.GetValue<bool>("RateLimiting:Disabled"))
    app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapProjectEndpoints();
app.MapBoardEndpoints();
app.MapColumnEndpoints();
app.MapCardEndpoints();
app.MapNotificationEndpoints();
app.MapPushNotificationEndpoints();
app.MapHealthEndpoints();
app.MapSignalREndpoints();

app.Run();

public partial class Program { }
