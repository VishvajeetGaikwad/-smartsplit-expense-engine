using Carter;
using SmartSplit.API.Hubs;
using SmartSplit.API.Services;
using SmartSplit.Application;
using SmartSplit.Application.Abstractions;
using SmartSplit.Infrastructure;
using SmartSplit.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ═══════════════════════════════════════════
// Services
// ═══════════════════════════════════════════
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices();
builder.Services.AddCarter();

// SignalR for real-time updates
builder.Services.AddSignalR();
builder.Services.AddSingleton<INotificationService, SignalRNotificationService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SmartSplit API", Version = "v1" });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    options.AddPolicy("SignalR", policy =>
        policy.AllowAnyMethod().AllowAnyHeader()
              .SetIsOriginAllowed(_ => true)
              .AllowCredentials());
});

var app = builder.Build();

// ═══════════════════════════════════════════
// Seed database
// ═══════════════════════════════════════════
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SmartSplitDbContext>();
    db.Database.EnsureCreated();
}

// ═══════════════════════════════════════════
// Middleware
// ═══════════════════════════════════════════
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

// Serve Angular SPA from wwwroot (production Docker build)
app.UseDefaultFiles();
app.UseStaticFiles();

// Global exception handler
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (KeyNotFoundException ex)
    {
        context.Response.StatusCode = 404;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsJsonAsync(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred.", detail = ex.Message });
    }
});

app.MapCarter();
app.MapHub<ExpenseHub>("/hubs/expenses").RequireCors("SignalR");
app.MapGet("/health", () => Results.Ok("Healthy"));

// SPA fallback: serve index.html for Angular routes
app.MapFallbackToFile("index.html");

app.Run();
