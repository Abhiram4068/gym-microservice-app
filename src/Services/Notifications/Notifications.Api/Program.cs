using System;
using Notifications.Application.Interfaces;
using Notifications.Infrastructure;
using Notifications.Infrastructure.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

var identityApiUrl = builder.Configuration["ServiceUrls:IdentityApi"] ?? "http://localhost:5256";
builder.Services.AddHttpClient<IGymContactClient, IdentityGymContactClient>(client =>
{
    client.BaseAddress = new Uri(identityApiUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Notifications.Api" }));

app.Run();
