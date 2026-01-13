# ActionableIdeas Setup Guide

**Date**: 2026-01-12  
**Status**: V1 MVP - Ready for local development  
**Prerequisites**: .NET 10 SDK, SQL Server Express, Visual Studio Code or Visual Studio 2025

---

## Step 1: Database Setup

### Create the Database

```powershell
# Open SQL Server Management Studio or use sqlcmd
# Create database (EF will auto-migrate schema on first run, but you can pre-create)

sqlcmd -S "DESKTOP-NIBJESD\SQLEXPRESS" -U sa -P "<-Redacted->#d"
GO

CREATE DATABASE ActionableInfoDb;
GO

USE ActionableInfoDb;
GO

-- Verify
SELECT name FROM sys.databases WHERE name = 'ActionableInfoDb';
GO

EXIT
```

### Configure User Secrets (Local Dev)

```powershell
cd ActionableIdeas\ActionableIdeas.ApiService

# Initialize user secrets (creates .secrets.json)
dotnet user-secrets init

# Set secrets (leave empty if using stub classifier for testing)
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://your-resource.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4-1"

# Verify secrets are stored
dotnet user-secrets list
```

### Connection String Location

The connection string is configured in `appsettings.Development.json` (which is added to .gitignore):

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=DESKTOP-NIBJESD\\SQLEXPRESS;Initial Catalog=ActionableInfoDb;Integrated Security=true;Encrypt=false"
}
```

**Note**: Connection strings are excluded from the main `appsettings.json` to prevent committing credentials to git. Development configuration is in `appsettings.Development.json`, which should be in .gitignore.

---

## Step 2: Build the Solution

```powershell
cd ActionableIdeas

# Restore dependencies
dotnet restore

# Build all projects
dotnet build ActionableIdeas.slnx

# Expected output:
# Build succeeded. (warnings OK)
```

---

## Step 3: Run Migrations

EF Core migrations will run automatically on app startup, but you can apply them manually:

```powershell
cd ActionableIdeas.ApiService

# Add a migration (if schema changes)
dotnet ef migrations add InitialCreate `
  --context ActionableIdeasDbContext

# Apply migrations (runs on app startup anyway)
dotnet ef database update `
  --context ActionableIdeasDbContext

# Verify tables were created
# Check ActionableInfoDb in SQL Management Studio:
# - CaptureItems
# - InboxLogs
# - People
# - Projects
# - Ideas
# - AdminItems
```

---

## Step 4: Run Locally with Aspire

```powershell
cd ActionableIdeas

# Start the AppHost (orchestrates API + Web + SQL)
dotnet run --project ActionableIdeas.AppHost

# Expected console output:
# [info] Aspire.Hosting: Started service 'apiservice' with URL https://localhost:5000
# [info] Aspire.Hosting: Started service 'web' with URL https://localhost:5100
# [info] Aspire.Hosting: Aspire Dashboard available at http://localhost:18888
```

### Access the App

- **Web UI (Capture Form)**: https://localhost:5100
- **API Swagger Docs**: https://localhost:5000/swagger
- **Aspire Dashboard** (monitoring): http://localhost:18888

---

## Step 5: Test the Capture Flow

### Option A: Via Web UI

1. Open https://localhost:5100 in browser
2. Type an idea: "Meeting with John tomorrow"
3. Click "Submit Idea"
4. Expected: Success message appears

### Option B: Via API (curl/Postman)

```powershell
$userId = [guid]::NewGuid()

$body = @{
    rawText = "Lunch meeting with Sarah"
    clientMessageId = [guid]::NewGuid().ToString()
} | ConvertTo-Json

curl.exe -X POST https://localhost:5000/api/capture `
  -H "Content-Type: application/json" `
  -H "X-User-Id: $userId" `
  -d $body `
  -k  # ignore self-signed cert

# Expected: 202 Accepted
```

### Option C: Check Inbox Log

```powershell
$userId = "your-guid-here"

curl.exe -X GET https://localhost:5000/api/capture/inbox `
  -H "X-User-Id: $userId" `
  -k

# Expected: JSON array of processed ideas with classification
```

---

## Step 6: Monitor Background Processing

### In Aspire Dashboard

1. Navigate to http://localhost:18888
2. Click "Services" → "apiservice"
3. View logs in real-time
4. Watch `CaptureProcessorWorker` pull items and classify them

### In SQL

```sql
USE ActionableInfoDb;

-- View captured ideas
SELECT * FROM CaptureItems;

-- View processed inbox log (audit trail)
SELECT * FROM InboxLogs ORDER BY CreatedAt DESC;

-- View classified items
SELECT * FROM Ideas;
SELECT * FROM Projects;
SELECT * FROM People;
SELECT * FROM AdminItems;
```

---

## Step 7: Run Tests

```powershell
cd ActionableIdeas

# Run all unit tests
dotnet test ActionableIdeas.Tests

# Run specific test class
dotnet test ActionableIdeas.Tests --filter "ClassName=ClassificationTests"
```

---

## Troubleshooting

### SQL Connection Error

```
SqlException: A network-related or instance-specific error...
```

**Solution**:
1. Verify SQL Server Express is running: `Services.msc` → SQL Server (SQLEXPRESS)
2. Verify connection string in `appsettings.Development.json`
3. Check credentials (sa / password)

### Azure OpenAI Auth Error

```
AuthenticationFailedException: Service request failed...
```

**Solution**:
1. If testing, use stub classifier (leave `AzureOpenAI:Endpoint` empty)
2. Verify `DefaultAzureCredential()` has permissions:
   ```powershell
   az login
   az account show
   ```
3. Verify Key Vault has `DefaultConnection` secret

### Blazor WASM API Calls Fail

```
cors error in browser console
```

**Solution**:
- Ensure API is running on https://localhost:5000
- Check CORS headers in `Program.cs` (add if needed):
  ```csharp
  builder.Services.AddCors(options =>
  {
      options.AddPolicy("AllowLocalhost", builder =>
      {
          builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
      });
  });
  app.UseCors("AllowLocalhost");
  ```

---

## Next Steps

1. **Phase 1.5**: Build inbox UI to see classified items
2. **Phase 1.5**: Add daily digest scheduled job
3. **Phase 2**: Deploy to Azure Container Apps
4. **Phase 2**: Implement CockroachDB migration POC

---

## File Locations

```
G:\repos\ActionableIdeas\
├── ActionableIdeas\                      # Solution folder
│   ├── ActionableIdeas.slnx              # Solution file
│   ├── global.json                       # .NET version
│   ├── ActionableIdeas.AppHost\          # Aspire orchestrator
│   ├── ActionableIdeas.ApiService\       # Backend API
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json  # Local config
│   │   ├── Data\ActionableIdeasDbContext.cs
│   │   ├── Models\
│   │   ├── Services\
│   │   ├── Controllers\CaptureController.cs
│   │   └── Program.cs
│   ├── ActionableIdeas.Web\              # Blazor frontend
│   │   ├── wwwroot\index.html
│   │   ├── Components\Pages\Home.razor
│   │   └── IdeaCaptureService.cs
│   └── ActionableIdeas.Tests\            # Tests
├── README.md                             # Main documentation
├── specs\001-create-or-update\spec.md   # Architecture spec
├── docs\                                 # Additional docs
├── scripts\                              # PowerShell helpers
└── PromptTracking\                       # Session logs
```

---

## Quick Commands

```powershell
# Build
dotnet build ActionableIdeas.slnx

# Run
dotnet run --project ActionableIdeas.AppHost

# Test
dotnet test ActionableIdeas.Tests

# View SQL
# Open: SQL Server Management Studio → DESKTOP-NIBJESD\SQLEXPRESS → ActionableInfoDb

# Stop app
# Ctrl+C in terminal

# Reset database (dangerous!)
# delete from CaptureItems; delete from InboxLogs; delete from Ideas; etc.
```

---

**Status**: Ready to start development  
**Owner**: bizcad  
**Last Updated**: 2026-01-12
