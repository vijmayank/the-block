// backend/TheBlock.Api/Program.cs
using Microsoft.EntityFrameworkCore;
using TheBlock.Api.Data;
using TheBlock.Api.Hubs;
using TheBlock.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite("Data Source=auction.db"));

builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p => p
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddSignalR();
builder.Services.AddHttpClient<IAnthropicService, AnthropicService>();
builder.Services.AddSingleton<IBotBiddingService, BotBiddingService>();
builder.Services.AddHostedService(sp => (BotBiddingService)sp.GetRequiredService<IBotBiddingService>());

builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IBidRepository, BidRepository>();
builder.Services.AddScoped<IBidService, BidService>();

var app = builder.Build();

// Seed on startup
using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var cfg = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    ctx.Database.EnsureCreated();
    await SeedData.InitializeAsync(ctx, cfg, log);
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseStaticFiles();
app.UseCors();
app.MapHub<BidHub>("/hubs/bid");
app.MapControllers();
app.Run();
