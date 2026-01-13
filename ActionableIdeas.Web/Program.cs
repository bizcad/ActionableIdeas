using ActionableIdeas.Web;
using ActionableIdeas.Web.Components;

var builder = WebApplication.CreateBuilder(args);

// REMOVE this for now:
// builder.WebHost.ConfigureKestrel(_ => { });

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddOutputCache();

// Authentication will be added in Phase 1.5 with proper implementation
// For now, register basic authorization and cascading state
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Add HttpClient for service discovery
builder.Services.AddHttpClient<WeatherApiClient>(client =>
{
    client.BaseAddress = new("https+http://apiservice");
});

// REMOVE this too – you don’t need MVC here:
// builder.Services.AddMvc();

var app = builder.Build();

// Add health check endpoint for Aspire dashboard
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

// Add detailed logging for debugging
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("✅ Web app starting - Service Defaults configured");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);

// Debug endpoint to see configuration
app.MapGet("/debug/info", () =>
{
    logger.LogInformation("🔍 /debug/info endpoint called");
    return Results.Ok(new { 
        environment = app.Environment.EnvironmentName,
        contentRoot = app.Environment.ContentRootPath,
        timestamp = DateTime.UtcNow
    });
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseAntiforgery();

app.UseOutputCache();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();
