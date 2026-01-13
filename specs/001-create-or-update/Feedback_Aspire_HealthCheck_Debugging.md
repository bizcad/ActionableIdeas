# Feedback: Aspire Dashboard, Health Checks, and Blazor Web Project Debugging

> Solution root: `G:\repos\ActionableIdeas`  
> Projects:
> - `ActionableIdeas.Web` (Blazor, .NET 10)
> - `ActionableIdeas.ApiService` (.NET 10)
> - `ActionableIdeas.AppHost` (Aspire AppHost, .NET 10)
> - `ActionableIdeas.ServiceDefaults`

This document summarizes a multi-hour attempt to diagnose why the Aspire dashboard shows the Blazor web app resource (`webfrontend`) as **Unhealthy** and why breakpoints in `ActionableIdeas.Web\Program.cs` were not being hit, even though the web project appears to be running.

I plan to attach screenshots from Visual Studio and the Aspire dashboard when I submit this via the VS feedback tool.

---

## High-level symptoms

1. **Aspire dashboard health status**
   - Resource `webfrontend` (mapped to `ActionableIdeas.Web`) consistently shows as **Running (Unhealthy)**.
   - The health check error in the dashboard reports something equivalent to:
     - *"Discover endpoint #0 is not responding with code in 200...200 range, the current status is NotFound."*
   - The dashboard shows `webfrontend` endpoint links such as `https://localhost:7269` or other ports that often end up returning 404.

2. **Health endpoint behavior**
   - I added a minimal health endpoint to the Blazor web app:

     ```csharp
     // ActionableIdeas.Web\Program.cs
     app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));
     ```

   - At various points, a `curl` command **did** return `Healthy` for some port (e.g., `http://localhost:58382/health`), but that port did not remain stable between runs and did not match what Aspire thought the web endpoint was.
   - When hitting the ports Aspire showed for `webfrontend` (e.g., `https://localhost:7269/health` or `http://localhost:5143/health`), requests often returned 404 or no body at all.

3. **Breakpoints in `Program.cs` not being hit**
   - I placed a breakpoint on the first line of `ActionableIdeas.Web\Program.cs`:

     ```csharp
     var builder = WebApplication.CreateBuilder(args);
     ```

   - Even when `ActionableIdeas.Web` was set as the **startup project** and I pressed F5, the breakpoint was never hit.
   - At one point, Visual Studio gave a message similar to (from an earlier phase):

     > "The breakpoint will not currently be hit. A copy of Program.cs was found in ActionableIdeas.ApiService.dll, but the current source code is different from the version built into ActionableIdeas.ApiService.dll."

   - This suggests PDB/source mismatch and/or that the debugger was binding `Program.cs` breakpoints to the wrong assembly.

4. **Requests appear to connect but return empty / no body**
   - Example commands and results:

     ```powershell
     # ports shown by logs for webfrontend in some runs
     curl http://localhost:5143/health
     curl http://localhost:5143/debug/info

     curl https://localhost:7269/health
     curl https://localhost:7269/debug/info

     # also tried dynamically observed ports like
     curl http://localhost:58382/health   # returned Healthy in one run
     curl http://localhost:58527/health   # connection failed in another
     ```

   - Frequently, the commands above produced **no visible body or error** (just a blank line), even though the console logs clearly showed the app listening on those ports and the `Content root path` pointing at `ActionableIdeas.Web`.

---

## Project configuration details

### 1. AppHost

`ActionableIdeas.AppHost\AppHost.cs` currently looks like:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// The ApiService reads its connection string from appsettings.json
// No need to add it here as a Aspire resource reference

var apiService = builder.AddProject<Projects.ActionableIdeas_ApiService>("apiservice")
    .WithHttpHealthCheck("/health");

// Web frontend
builder.AddProject<Projects.ActionableIdeas_Web>("webfrontend")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
```

Earlier iterations tried:

- `.WithDefaultHealthCheck()` on the web project (but that extension method does not exist in this Aspire version; CS1061 was raised).
- A hard-coded absolute URL e.g. `.WithHttpHealthCheck("http://localhost:58382/health")`, which worked only for one run and then failed as ports changed.

### 2. Web project (.csproj)

`ActionableIdeas.Web\ActionableIdeas.Web.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\ActionableIdeas.ServiceDefaults\ActionableIdeas.ServiceDefaults.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.1" />
    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly.DevServer" Version="10.0.1" PrivateAssets="all" />
  </ItemGroup>

</Project>
```

Notable: the project references `Microsoft.AspNetCore.Components.WebAssembly.DevServer` even though the app is using `WebApplication.CreateBuilder(args)` and `AddRazorComponents().AddInteractiveServerComponents()` (server-side hosting model).

### 3. Web launchSettings

`ActionableIdeas.Web\Properties\launchSettings.json`:

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://localhost:5143",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "https://localhost:7269;http://localhost:5143",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

These ports match the logs when running the web project by itself:

```text
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:7269
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5143
info: Microsoft.Hosting.Lifetime[0]
      Content root path: G:\repos\ActionableIdeas\ActionableIdeas.Web
```

### 4. Web `Program.cs`

Final (current) version at the time of writing:

```csharp
using ActionableIdeas.Web;
using ActionableIdeas.Web.Components;

var builder = WebApplication.CreateBuilder(args);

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

var app = builder.Build();

// Add health check endpoint for Aspire dashboard
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" }));

// Add detailed logging for debugging
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Web app starting - Service Defaults configured");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);

// Debug endpoint to see configuration
app.MapGet("/debug/info", () =>
{
    logger.LogInformation("/debug/info endpoint called");
    return Results.Ok(new
    {
        environment = app.Environment.EnvironmentName,
        contentRoot = app.Environment.ContentRootPath,
        timestamp = DateTime.UtcNow
    });
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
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
```

This should expose `/health` and `/debug/info` using the same endpoints as the rest of the app.

### 5. ApiService `Program.cs` (for context)

`ActionableIdeas.ApiService\Program.cs` is a straightforward minimal API with an EF Core DbContext and an OpenAPI endpoint. It does **not** currently define `/health`, although at one point we briefly experimented with adding a health endpoint there as well.

---

## Attempts made and their outcomes

This is an approximate chronological list of debugging attempts.

1. **Add `/health` to Web**
   - Added `app.MapGet("/health", ...)` to `ActionableIdeas.Web\Program.cs`.
   - `AppHost` already had `.WithHttpHealthCheck("/health")` for `webfrontend`.
   - Result: Aspire dashboard still reported Unhealthy with a 404 for `/health` on whatever endpoint it thought `webfrontend` was using.

2. **Verify resources configuration in AppHost**
   - Confirmed `AppHost.cs`:
     - `apiservice` ? project `ActionableIdeas_ApiService` with `.WithHttpHealthCheck("/health")`.
     - `webfrontend` ? project `ActionableIdeas_Web` with `.WithExternalHttpEndpoints().WithHttpHealthCheck("/health").WithReference(apiService)`.
   - Verified that `ActionableIdeas.AppHost` `launchSettings.json` only sets dashboard and resource service URLs and does not override app ports.

3. **Curl against discovered ports**
   - When running under AppHost, Aspire logs for Web showed ports like:

     ```text
     Now listening on: https://localhost:58318
     Now listening on: http://localhost:58319
     Content root path: G:\repos\ActionableIdeas\ActionableIdeas.Web
     ```

   - `curl` against these ports (with `/health` and `/debug/info`) frequently returned nothing or 404.
   - At one point, `curl https://localhost:7526/health` returned `Healthy`, but that port corresponded to `ApiService`, not Web.

4. **Try `.WithDefaultHealthCheck()`**
   - Attempted to use `.WithDefaultHealthCheck()` on the web project in `AppHost.cs`; this resulted in:

     > CS1061: `IResourceBuilder<ProjectResource>` does not contain a definition for `WithDefaultHealthCheck`...

   - This indicates the template/docs have diverged from the APIs available in Aspire 13.0.1 (or that a using/extension assembly was missing).

5. **Hard-code absolute URL in `WithHttpHealthCheck`**
   - Temporarily changed the web health check to:

     ```csharp
     .WithHttpHealthCheck("http://localhost:58382/health")
     ```

   - `curl` to `http://localhost:58382/health` returned `Healthy` **for one run**, but subsequent runs used different ports and the hard-coded value broke again.

6. **Pin Kestrel ports via `appsettings.Development.json`**
   - Added a `Kestrel:Endpoints` section to `ActionableIdeas.Web\appsettings.Development.json` to fix ports at 5100/5101:

     ```json
     {
       "Logging": {
         "LogLevel": {
           "Default": "Information",
           "Microsoft.AspNetCore": "Warning"
         }
       },
       "Kestrel": {
         "Endpoints": {
           "Http": { "Url": "http://localhost:5100" },
           "Https": { "Url": "https://localhost:5101" }
         }
       }
     }
     ```

   - Temporarily added `builder.WebHost.ConfigureKestrel(_ => { });` to `Program.cs` to ensure config was read.
   - After rebuilds and clean runs, `curl` to `http://localhost:5100/health` and `http://localhost:5100/debug/info` still returned nothing. Logs did not consistently show the app using 5100/5101.
   - This attempt was rolled back to avoid further confusion.

7. **Run Web project standalone as startup project**
   - Set `ActionableIdeas.Web` as the startup project.
   - F5 shows Web logs:

     ```text
     Now listening on: https://localhost:7269
     Now listening on: http://localhost:5143
     Content root path: G:\repos\ActionableIdeas\ActionableIdeas.Web
     ```

   - However, a breakpoint on `var builder = WebApplication.CreateBuilder(args);` in `Program.cs` is **not hit**.
   - `curl http://localhost:5143/health` and `curl http://localhost:5143/debug/info` produce no visible output, despite the logs saying the app is running.
   - The browser opened to `https://localhost:7269` shows a *"This localhost page can’t be found"* message (HTTP 404), even though the template components and Razor setup should render a Blazor page.

8. **Full clean and rebuild across solution**
   - Deleted `bin` and `obj` directories for `ActionableIdeas.Web`, `ActionableIdeas.ApiService`, and `ActionableIdeas.AppHost`.
   - Performed `Clean` + `Rebuild Solution`.
   - Behavior remained the same: Web logs show ports and startup, but breakpoints in `Program.cs` are not hit, and `/health` gives no body.

---

## Observations and suspicions

1. **Debug symbol / source mapping issues**
   - The earlier message about `Program.cs` being found in `ActionableIdeas.ApiService.dll` suggests that the debugger may at some point have associated the wrong PDB with the current source file.
   - Even after cleaning and rebuilding, breakpoints in `ActionableIdeas.Web\Program.cs` do not bind when running Web directly, despite the correct project being the startup project and the app clearly starting.

2. **Interaction between Blazor WebAssembly DevServer and Aspire**
   - The web project references `Microsoft.AspNetCore.Components.WebAssembly.DevServer` while being used as a server-side (interactive server) app in an Aspire distributed application.
   - It appears the dev server (or some aspect of the tooling) may be:
     - Launching the app under a different process / environment where PDBs aren’t matching the source.
     - Causing the effective listening ports to change unpredictably, which confuses Aspire’s health checks and the manual `curl` tests.

3. **Aspire health check & endpoint discovery mismatch**
   - Aspire’s `WithExternalHttpEndpoints().WithHttpHealthCheck("/health")` on `webfrontend` expects a discovered endpoint.
   - But the dashboard keeps showing stale or non-functional URLs (e.g. `https://localhost:7269` when the working port is something else in other runs).
   - There is no obvious way in the current templates/tooling to make Aspire’s understanding of the `webfrontend` endpoint match the actual dev server port without hard-coding ports that change or fighting Kestrel configuration.

4. **Upgrade to Aspire 13.0.1 may have changed behavior**
   - The Aspire dashboard itself recommended upgrading from 13.0 to 13.0.1.
   - The problems with health checks and port mismatches started (or at least became noticeable) after following that recommendation.
   - It is possible the templates or docs still assume APIs like `WithDefaultHealthCheck` that aren’t available or wired the same way in 13.0.1.

---

## What would be most helpful from the VS / Aspire team

1. **A clear, working template for: Blazor (server or WASM) + Aspire AppHost + health checks**
   - A sample solution where:
     - The web project exposes `/health` (or a conventional health endpoint).
     - The AppHost config uses only relative paths (no hard-coded ports).
     - Aspire consistently shows the web resource as Healthy.
     - Breakpoints in `Program.cs` bind and hit reliably.

2. **Guidance on using `Microsoft.AspNetCore.Components.WebAssembly.DevServer` with Aspire**
   - Is it recommended to use the WASM dev server in a project that is also hosted via Aspire/AppHost?
   - Are there known issues with PDB/source mapping or port discovery in this scenario?
   - If the guidance is to *avoid* the dev server for Aspire-hosted scenarios, explicit documentation would help.

3. **Better diagnostics when health check endpoints 404 or misalign**
   - The dashboard reports `Discover endpoint #0 is not responding with code in 200...200 range`, but it is not immediately clear *which* concrete URL that equates to, or what discovery rules produced it.
   - A details view that shows something like `GET http://localhost:XXXXX/health ? 404` would make it far easier to reason about vs. the app’s actual logs.

4. **Clarification on the availability of `WithDefaultHealthCheck`**
   - The error CS1061 for `WithDefaultHealthCheck` suggests either:
     - Missing or changed extension methods between Aspire versions, or
     - Missing `using`/package that templates assume.
   - If `WithDefaultHealthCheck` is no longer intended for use (or requires a specific reference), that should be called out when the dashboard suggests upgrading.

5. **Tooling support for resetting symbol/source mappings**
   - When Visual Studio detects that breakpoints in `Program.cs` are being resolved to the wrong assembly (e.g. ApiService DLL for Web), having a guided “reset symbol cache and re-bind all breakpoints for this project” action would be helpful.

---

## Current status

- `ActionableIdeas.Web` runs and logs that it is listening on `https://localhost:7269` and `http://localhost:5143` when run directly as startup project.
- Aspire AppHost starts `ApiService` and the dashboard normally, but `webfrontend` remains Unhealthy.
- Breakpoints in `ActionableIdeas.Web\Program.cs` are not hit when running either the Web project alone or via AppHost.
- Hitting `/health` and `/debug/info` via `curl` against the advertised ports does not consistently return the expected content.

Given how entangled the dev server, Aspire, port discovery, and debug symbol mapping appear to be in this solution, I am considering creating a brand new Aspire + Blazor solution from the latest template and migrating code over. I wanted to provide this detailed record first in case it helps the team reproduce or recognize potential issues in the current tooling.
