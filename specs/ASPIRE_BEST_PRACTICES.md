# Aspire Setup Best Practices & Lessons Learned

**Date**: 2026-01-13  
**Status**: Iteration 2 - Post-MVP Setup Refinements  
**Scope**: Checklist + memo for future Aspire project creation

---

## Overview

This document captures lessons learned and best practices discovered during the ActionableIdeas MVP setup. It serves as a checklist for creating similar .NET Aspire projects to avoid common configuration issues around dependencies, authentication, database configuration, and secrets management.

---

## 🚨 Critical Issues Found & Resolved

### Issue 1: Missing Project References in Web App
**Problem**: The Web app showed "Unhealthy" status in Aspire Dashboard because it couldn't find ApiService types.

**Root Cause**: The Web project (`ActionableIdeas.Web.csproj`) lacked:
- `<ProjectReference>` to `ActionableIdeas.ApiService`
- Proper `using` statements for ApiService namespaces
- DbContext registration for local data access

**Solution**:
```xml
<!-- Add to Web.csproj -->
<ProjectReference Include="..\ActionableIdeas.ApiService\ActionableIdeas.ApiService.csproj" />

<!-- Add packages (latest stable versions) -->
<PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.13" />
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.1" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.1" />
```

```csharp
// Add to Program.cs
using ActionableIdeas.ApiService.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(...);

builder.Services.AddCascadingAuthenticationState();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ActionableIdeasDbContext>(options =>
    options.UseSqlServer(connectionString));

// Later in middleware setup
app.UseAuthentication();
app.UseAuthorization();
```

**Lesson**: Always ensure Web project can access shared DbContext and authentication services from ApiService.

---

### Issue 2: Connection String Hardcoded in AppHost
**Problem**: Aspire Dashboard showed "ConnectionString:DefaultConnection" instead of the actual connection string value.

**Root Cause**: Using `builder.AddConnectionString()` in AppHost.cs created a resource parameter instead of letting ApiService read from its config.

**Solution**:
```csharp
// REMOVE this from AppHost.cs:
var connectionString = "Data Source=...";
builder.AddConnectionString("DefaultConnection", connectionString);

// Instead, let ApiService read from appsettings.Development.json
```

**Lesson**: For local development, let each service read its own configuration from `appsettings.Development.json`. Only use `AddConnectionString()` for services that don't have appsettings access.

---

### Issue 3: Database Credentials in Git
**Problem**: Connection strings with passwords were embedded in configuration files.

**Root Cause**: `appsettings.json` contained hardcoded credentials that would be committed to git.

**Solution**:
1. Create `.gitignore` entry for sensitive folders:
   ```
   # CRITICAL: Never commit connection strings, passwords, or API keys
   ApplicationInfo/
   secrets.json
   *.env
   *.env.local
   ```

2. Move connection strings to Development config (which should also be in .gitignore):
   ```json
   // appsettings.json (safe - no credentials)
   {
     "Logging": { ... },
     "AllowedHosts": "*"
   }
   
   // appsettings.Development.json (in .gitignore - has credentials)
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=...;Password=..."
     }
   }
   ```

3. Create a reference file for local setup:
   ```
   ApplicationInfo/local.env.example
   - Shows structure without actual values
   - Developers copy to local.env and fill in their values
   ```

**Lesson**: Separate public config from Development-specific secrets. Use `.gitignore` aggressively.

---

### Issue 4: Aspire Dashboard Version Outdated
**Problem**: Dashboard shows "Update now: Aspire 13.1.0 is available" notification.

**Solution**: Upgrade all Aspire packages systematically:

```xml
<!-- AppHost.csproj -->
<Project Sdk="Aspire.AppHost.Sdk/13.1.0">
  <ItemGroup>
    <PackageReference Include="Aspire.Hosting" Version="13.1.0" />
    <PackageReference Include="Aspire.Hosting.SqlServer" Version="13.1.0" />
  </ItemGroup>
</Project>
```

Command to upgrade:
```powershell
dotnet nuget update --property Version=13.1.0 --source nuget.org
# or manually update each Version="13.1.0" in csproj files
```

**Lesson**: Pin all Aspire packages to the same minor version for consistency.

---

## ✅ Aspire Project Creation Checklist

### Pre-Project Setup

- [ ] **Repository Configuration**
  - Create `.gitignore` with entries for `ApplicationInfo/`, `*.env`, `.secrets/`, `obj/`, `bin/`
  - Reference: See [ActionableIdeas/.gitignore](../../.gitignore)

- [ ] **Secrets & Configuration Folder**
  - Create `ApplicationInfo/` folder at repo root
  - Create `ApplicationInfo/local.env.example` with structure (no values)
  - Add pattern to .gitignore: `ApplicationInfo/`
  - Developers copy `local.env.example` → `local.env` and fill values locally
  - Reference: See [ApplicationInfo/local.env.example](../../ApplicationInfo/local.env.example)

- [ ] **Logging & Tracking**
  - Create `PromptTracking/` folder for session logs
  - Create `PromptTracking/session-log.ps1` for PowerShell session tracking
  - Reference QuestionManager pattern: `G:\repos\QuestionManager\PromptTracking\`
  - Reference: See [PromptTracking/](../../PromptTracking/)

- [ ] **Development Scripts**
  - Create `scripts/` folder with PowerShell helpers
  - Create `scripts/setup.ps1` for one-command dev environment setup
  - Create `scripts/Microsoft.PowerShell_profile.ps1` for shell aliases/config
  - Reference: See [scripts/](../../scripts/)

### Project Structure

- [ ] **AppHost Configuration**
  - ✅ Create `ActionableIdeas.AppHost` using `Aspire.AppHost.Sdk`
  - ✅ Add `Aspire.Hosting` + `Aspire.Hosting.SqlServer` packages (version 13.1.0+)
  - ✅ Reference ApiService and Web projects
  - ✅ Do NOT hardcode connection strings - let services read from their config
  - Reference: See [AppHost.cs](../ActionableIdeas.AppHost/AppHost.cs)

- [ ] **ServiceDefaults Configuration**
  - ✅ Create shared `ActionableIdeas.ServiceDefaults` project
  - ✅ Include health checks, resilience, telemetry setup
  - ✅ Both ApiService and Web reference this
  - **Latest Package Versions**:
    - Azure.Identity: 1.15.0
    - Microsoft.Extensions.Http.Resilience: 10.0.1
    - Microsoft.Extensions.ServiceDiscovery: 10.0.17
    - OpenTelemetry (all packages): 1.14.0
  - Reference: See [Extensions.cs](../ActionableIdeas.ServiceDefaults/Extensions.cs)

- [ ] **ApiService Project**
  - ✅ Add authentication package if needed (for server-side auth)
  - ✅ Set `<UserSecretsId>` in csproj
  - ✅ Create `appsettings.json` (public config, NO credentials)
  - ✅ Create `appsettings.Development.json` (add to .gitignore, has connection string)
  - ✅ Register DbContext in Program.cs
  - ✅ Call `builder.AddServiceDefaults()`
  - **EF Core Packages**: Use version 10.0.1 (LTS, aligned with .NET 10, full Aspire support)
    ```xml
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.1" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.1" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.1" />
    ```

- [ ] **Web Project Configuration**
  - ✅ Add `<ProjectReference>` to ApiService (not just ServiceDefaults)
  - ✅ Add latest data packages: `Microsoft.EntityFrameworkCore.SqlServer` (10.0.1), `.Design` (10.0.1)
  - ✅ Authentication is built into .NET 10 - NO separate package needed
  - ✅ Import ApiService namespaces in Program.cs
  - ✅ Register DbContext (shared with ApiService for local data access)
  - ✅ Setup authentication middleware and cascading auth state
  - ✅ Call `builder.AddServiceDefaults()`
  - Reference: See [Program.cs](../ActionableIdeas.Web/Program.cs)

### Configuration Management

- [ ] **Local Development (appsettings.Development.json)**
  - Create `ActionableIdeas.ApiService/appsettings.Development.json`
  - Include connection string with actual local credentials
  - Add to .gitignore to prevent accidental commit
  - Format for local SQL Server Express:
    ```
    Data Source=DESKTOP-[YOUR-PC]\SQLEXPRESS;Initial Catalog=ActionableInfoDb;Integrated Security=true;Encrypt=false
    ```

- [ ] **Database Configuration**
  - Create database with descriptive name (e.g., `ActionableInfoDb`)
  - Update ALL references:
    - `appsettings.Development.json` - connection string
    - `scripts/setup.ps1` - database creation
    - `docs/SETUP.md` - documentation
    - `docs/QUICKSTART.md` - quick reference
    - Migration context names if using "Db" suffix
  - Search codebase for old name before first run
  - Reference: See database name migration in this project (ActionableDb → ActionableInfoDb)

### Documentation

- [ ] **Setup Documentation**
  - Create `docs/SETUP.md` with step-by-step dev environment setup
  - Include database creation, migrations, user secrets
  - Include troubleshooting for common errors
  - Reference: See [SETUP.md](../../docs/SETUP.md)

- [ ] **Quick Start Guide**
  - Create `docs/QUICKSTART.md` for 5-minute MVP test
  - Include Web URL, API URL, Dashboard URL
  - Include sample API calls and SQL queries
  - Reference: See [QUICKSTART.md](../../docs/QUICKSTART.md)

- [ ] **README & Architecture**
  - Create comprehensive `README.md` with project overview, tech stack, folder structure
  - Create `specs/001-create-or-update/spec.md` with full technical specification
  - Reference: See [README.md](../../README.md)

- [ ] **This Document**
  - Include `specs/ASPIRE_BEST_PRACTICES.md` for next project
  - Reference: [ASPIRE_BEST_PRACTICES.md](./ASPIRE_BEST_PRACTICES.md)

### Telemetry & Development Tools

- [ ] **Session Logging**
  - Use `PromptTracking/session-log.ps1` to capture development session history
  - Helps with debugging and understanding past decisions
  - Reference: [session-log.ps1](../../PromptTracking/session-log.ps1)

- [ ] **PowerShell Profile**
  - Create shell aliases for common commands
  - Load `scripts/Microsoft.PowerShell_profile.ps1` in your profile
  - Useful aliases:
    - `aspire` → `dotnet run --project ActionableIdeas.AppHost`
    - `migrate` → `dotnet ef database update --project ActionableIdeas.ApiService`
  - Reference: [Microsoft.PowerShell_profile.ps1](../../scripts/Microsoft.PowerShell_profile.ps1)

---

## 🎯 Key Principles

### 1. **Separation of Concerns**
- AppHost = orchestration only, no business logic
- ApiService = backend logic, database access, business rules
- Web = frontend, UI, cascading auth state
- ServiceDefaults = shared infrastructure (health checks, telemetry, resilience)

### 2. **Configuration Hierarchy**
```
appsettings.json (public, no secrets)
  ↓ overridden by
appsettings.Development.json (gitignored, has secrets)
  ↓ overridden by
User Secrets (for sensitive values like API keys)
  ↓ overridden by
Environment Variables (production override)
```

### 3. **Secrets Management**
- **NEVER** commit passwords or API keys to git
- Use separate `ApplicationInfo/local.env.example` for documentation
- Use `.gitignore` aggressively
- Use User Secrets for development API keys
- Use Key Vault for production

### 4. **Project References**
- Web must reference both ServiceDefaults AND ApiService
- AppHost references both Web and ApiService
- ServiceDefaults is referenced by all (shared)
- This ensures Web can access ApiService types and DbContext

### 5. **Aspire Version Consistency**
- Keep all Aspire packages (Hosting, SqlServer, etc.) on same version
- Update regularly (13.0 → 13.1 → 14.0, etc.)
- Check Dashboard for update notifications

### 6. **Entity Framework Core 10 (LTS)**
- **Recommended Version**: EF Core 10.0.1+ (Long-Term Support through November 10, 2028)
- **Aligned with**: .NET 10 SDK/runtime and Aspire documentation
- **Supported Features**: JSON/vector data types, LINQ enhancements (LeftJoin/RightJoin), ExecuteUpdateAsync, Azure Cosmos DB
- **Update Strategy**: Keep on 10.x line; EF Core 11 expected November 2026
- **Package References**:
  ```xml
  <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.1" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.1" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.1" />
  ```

---

## 📋 Commands & Scripts

### Quick Start
```powershell
# Full setup
cd g:\repos\ActionableIdeas
.\scripts\setup.ps1

# Just build
dotnet build ActionableIdeas.slnx

# Just run
dotnet run --project ActionableIdeas.AppHost

# Just test
dotnet test ActionableIdeas.Tests
```

### Database Management
```powershell
# Create database (via setup.ps1 or manual)
sqlcmd -S "DESKTOP-NIBJESD\SQLEXPRESS" -Q "CREATE DATABASE ActionableInfoDb;"

# Run migrations
cd ActionableIdeas.ApiService
dotnet ef database update

# View tables
sqlcmd -S "DESKTOP-NIBJESD\SQLEXPRESS" -d ActionableInfoDb -Q "SELECT * FROM INFORMATION_SCHEMA.TABLES"
```

### Secret Management
```powershell
# Initialize user secrets
cd ActionableIdeas.ApiService
dotnet user-secrets init

# Set a secret
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://..."

# List all secrets
dotnet user-secrets list

# View secrets file location
dotnet user-secrets path
```

---

## 📚 Related Documentation

- **Session Logs**: See `PromptTracking/` folder for development session history
  - Example: [Session Log 20260112.md](../../PromptTracking/Session%20Log%2020260112.md)
  - Captured decision points, issues encountered, and resolutions

- **Setup Scripts**: See `scripts/` folder for automated environment setup
  - `setup.ps1` - Creates database, initializes secrets, restores packages
  - `Microsoft.PowerShell_profile.ps1` - Shell configuration and aliases

- **Architecture**: See `specs/001-create-or-update/` for technical specification
  - Full API contracts, database schema, service responsibilities

- **Quick Reference**: See `QUICK_REFERENCE.md` for common commands and SQL queries

---

## 🔄 Next Iteration Improvements

- [ ] Implement environment-specific configuration loading
- [ ] Add Azure Key Vault integration for production secrets
- [ ] Create DevContainer configuration for consistent dev environment
- [ ] Add GitHub Codespaces support
- [ ] Implement automated backup of ApplicationInfo template
- [ ] Create Copilot-assisted issue diagnosis for common Aspire problems

---

**Status**: Ready for reference in next Aspire project  
**Owner**: bizcad  
**Last Updated**: 2026-01-13
