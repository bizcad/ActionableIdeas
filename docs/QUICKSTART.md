# Development Quick Start

**TL;DR**: One command to run everything locally.

```powershell
cd G:\repos\ActionableIdeas\ActionableIdeas

# Prerequisites: SQL Server Express running, dotnet 10 installed
dotnet run --project ActionableIdeas.AppHost
```

Then open:
- **Web**: https://localhost:5100 (capture form)
- **API Docs**: https://localhost:5000/swagger
- **Dashboard**: http://localhost:18888 (Aspire monitoring)

---

## First Time Setup (5 minutes)

1. **Create database**:
   ```powershell
   sqlcmd -S "DESKTOP-NIBJESD\SQLEXPRESS" -U sa -P "<-Redacted->"
   # CREATE DATABASE ActionableInfoDb;
   ```

2. **Configure secrets** (if using Azure OpenAI):
   ```powershell
   cd ActionableIdeas\ActionableIdeas.ApiService
   dotnet user-secrets init
   dotnet user-secrets set "AzureOpenAI:Endpoint" "https://..."
   dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4-1"
   ```

3. **Run**:
   ```powershell
   dotnet run --project ActionableIdeas.AppHost
   ```

4. **Test**:
   - Go to https://localhost:5100
   - Type an idea
   - Click submit
   - Done!

---

## Check Logs

```powershell
# SQL (view captured ideas)
SELECT TOP 10 * FROM ActionableInfoDb.dbo.InboxLogs ORDER BY CreatedAt DESC;

# Aspire Dashboard
# http://localhost:18888 → Click 'apiservice' → View logs
```

---

## Troubleshoot

- **SQL won't connect**: Check `Services.msc` → SQL Server running?
- **API won't start**: Check `appsettings.Development.json` connection string
- **CORS error in browser**: API and Web on different ports? That's OK, should work.

---

For full setup, see [SETUP.md](SETUP.md)
