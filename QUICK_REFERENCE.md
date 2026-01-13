# 🚀 ActionableIdeas - Quick Reference Card

**Print This** | **Keep Handy** | **Reference While Building**

---

## 30-Second Summary

ActionableIdeas is a **"second brain" MVP** that captures your big ideas and automatically organizes them using AI.

- **What**: One-question survey ("What's your big idea?") → auto-classify → file
- **Tech**: Blazor WASM + ASP.NET Core API + SQL Server + Azure OpenAI
- **Status**: ✅ Complete scaffold, ready to build
- **Time to MVP**: 2 weeks (Phase 1 + 1.5)
- **Cost**: $0 (local) → ~$40–50/mo (production)

---

## Start Command

```powershell
cd G:\repos\ActionableIdeas\ActionableIdeas
dotnet run --project ActionableIdeas.AppHost
```

Then open:
- **Web**: https://localhost:5100
- **API**: https://localhost:5000/swagger
- **Monitor**: http://localhost:18888

---

## File Quick Links

| Need | File |
|------|------|
| 5-min start | [START_HERE.md](START_HERE.md) |
| Full overview | [README.md](README.md) |
| Architecture | [specs/001-create-or-update/spec.md](specs/001-create-or-update/spec.md) |
| Detailed setup | [docs/SETUP.md](docs/SETUP.md) |
| Troubleshoot | [docs/SETUP.md#troubleshooting](docs/SETUP.md) |
| Verify build | [CHECKLIST.md](CHECKLIST.md) |

---

## Key Commands

```powershell
# Build
dotnet build ActionableIdeas.slnx

# Run
dotnet run --project ActionableIdeas.AppHost

# Test
dotnet test ActionableIdeas.Tests

# Check for package updates
.\scripts\check-updates.ps1              # Show outdated packages
.\scripts\check-updates.ps1 -Interactive # Show and update interactively

# Migrate DB
cd ActionableIdeas.ApiService
dotnet ef database update

# Setup secrets (optional, for Azure OpenAI)
dotnet user-secrets init
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://..."
```

---

## Project Structure

```
Solution (ActionableIdeas.slnx)
├── AppHost                  → Aspire orchestrator
├── ApiService              → Backend API + EF Core
├── Web                     → Blazor WASM UI
├── ServiceDefaults         → Shared config
└── Tests                   → Unit tests
```

---

## Database Tables

```
CaptureItem        Raw input (what user typed)
    ↓
InboxLog           Audit trail (classification, confidence, status)
    ↓
People/Projects/Ideas/AdminItems   Final destination
```

---

## API Endpoints

| Method | Endpoint | Purpose |
|--------|----------|---------|
| POST | `/api/capture` | Submit idea |
| GET | `/api/capture/inbox` | View audit trail |
| PUT | `/api/capture/{id}/fix` | Fix classification |

---

## Testing Ideas

```powershell
# Via UI
# 1. Open https://localhost:5100
# 2. Type: "Meeting with John"
# 3. Click Submit
# 4. Check Aspire dashboard logs

# Via SQL
SELECT TOP 10 * FROM ActionableInfoDb.dbo.InboxLogs ORDER BY CreatedAt DESC;

# Via Swagger
# 1. Open https://localhost:5000/swagger
# 2. Try-it-out on POST /api/capture
```

---

## LLM Classification

**Buckets**: Person | Project | Idea | Admin

**Confidence**: 0.0–1.0

**Logic**:
- If confidence ≥ 0.6 → File to destination
- If confidence < 0.6 → Flag as `needsReview=true`

**Providers**:
- ✅ Azure OpenAI (real, cost: ~$0.10–1/1000)
- ✅ Stub (test, cost: $0)
- 🔄 Claude (pluggable, can add)

---

## Key Design Patterns

| Pattern | Implementation |
|---------|-----------------|
| **Idempotency** | ClientMessageId + unique index |
| **Async Processing** | IHostedService + queue |
| **Audit Trail** | InboxLog table (every step logged) |
| **Bouncer** | Confidence threshold (safe default) |
| **Pluggable** | ILlmProvider interface |
| **Fire-and-Forget** | 202 Accepted, process later |

---

## Configuration

**Local** (appsettings.Development.json):
```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=DESKTOP-NIBJESD\\SQLEXPRESS;..."
}
```

**Secrets** (user-secrets for sensitive):
```
AzureOpenAI:Endpoint
AzureOpenAI:DeploymentName
```

---

## Cost Breakdown (Production)

| Component | Cost |
|-----------|------|
| Database | $15/mo (Azure SQL) or free (CockroachDB) |
| API hosting | $20–50/mo (Container Apps) |
| Web hosting | $1/mo (Static Web Apps) |
| LLM | $0.10–1 per 1000 ideas |
| **Total** | **~$36–66/mo + LLM** |

---

## Troubleshooting Quick Links

| Issue | Solution |
|-------|----------|
| SQL Connection Error | [docs/SETUP.md#sql-connection-error](docs/SETUP.md#sql-connection-error) |
| Azure OpenAI Auth | [docs/SETUP.md#azure-openai-auth-error](docs/SETUP.md#azure-openai-auth-error) |
| CORS Error | [docs/SETUP.md#blazor-wasm-api-calls-fail](docs/SETUP.md#blazor-wasm-api-calls-fail) |
| Build Fails | Check [README.md#build--run](README.md#build--run) |

---

## Phase Timeline

```
Week 1: ✅ Scaffold (DONE)
Week 2: Inbox UI + Digests (Phase 1.5)
Week 3: Azure Deploy (Phase 2)
Week 4: CockroachDB POC (Phase 3)
```

---

## Important Notes

- ⚠️ No authentication UI yet (Phase 2)
- ⚠️ No inbox UI yet (Phase 1.5)
- ⚠️ No digest notifications yet (Phase 1.5)
- ✅ Fire-and-forget capture working
- ✅ Background classification working
- ✅ Audit trail working
- ✅ Stub classifier working (free testing)

---

## Success Checklist

- [ ] Scaffold builds: `dotnet build ActionableIdeas.slnx`
- [ ] AppHost runs: `dotnet run --project ActionableIdeas.AppHost`
- [ ] Web loads: https://localhost:5100
- [ ] Submit idea → success message
- [ ] Check logs: `SELECT * FROM ActionableInfoDb.dbo.InboxLogs`
- [ ] Tests pass: `dotnet test ActionableIdeas.Tests`

---

## Slack/Teams Template (When Done)

```
🎉 ActionableIdeas Scaffold Complete!

✅ 5 projects
✅ 43+ files
✅ ~2,500 lines of code
✅ ~3,000 lines of docs
✅ Ready to build

Next: Run it locally
$ cd ActionableIdeas
$ dotnet run --project ActionableIdeas.AppHost

Web: https://localhost:5100
API: https://localhost:5000/swagger
Monitor: http://localhost:18888

Timeline: 2 weeks to MVP (Phase 1 + 1.5)
Cost: $0 (local) → $40–50/mo (production)

Ready when you are! 🚀
```

---

**Generated**: 2026-01-12  
**Status**: ✅ READY TO BUILD  
**Bookmark This**: For quick reference during development
