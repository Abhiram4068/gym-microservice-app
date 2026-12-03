using GymPlatform.Common.Logging;
using Microsoft.EntityFrameworkCore;
using Notifications.Infrastructure;
using Notifications.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.AddGymSerilog("Notifications");

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseGymSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    if (!string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("DefaultConnection")))
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NotificationsDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
else
{
    app.UseHttpsRedirection();
}

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Notifications.Api" }));

app.Run();
