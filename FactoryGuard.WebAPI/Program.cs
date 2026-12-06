using Microsoft.EntityFrameworkCore;
using Serilog;
using FactoryGuard.Application.Interfaces;
using FactoryGuard.Infrastructure.Persistence;
using FactoryGuard.Infrastructure.Services;
using FactoryGuard.WebAPI.Hubs;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("Logs/factoryguard-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IApplicationDbContext>(provider =>
    provider.GetRequiredService<ApplicationDbContext>());

var aiBaseUrl = builder.Configuration["AiService:BaseUrl"] ?? ("http://127.0.0.1:" + "8003");
builder.Services.AddHttpClient<IPredictiveMaintenanceService, PythonPredictiveService>(client =>
{
    client.BaseAddress = new Uri(aiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(25);
});

builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHub<HmiHub>("/hubs/hmi");

app.Run();
