# ActionableIdeas V1 MVP Checklist

**Status**: Scaffold Complete ✅  
**Next**: Verify & test locally

---

## Pre-Flight Checks

- [ ] SQL Server Express installed and running
- [ ] .NET 10 SDK installed (`dotnet --version` shows 10.0.x)
- [ ] Visual Studio Code or Visual Studio 2025 open
- [ ] Clone/pull ActionableIdeas repo

---

## Database Setup

- [ ] Create `ActionableDb` in SQL Express
- [ ] Verify connection string in `appsettings.Development.json`
- [ ] Run EF migrations: `dotnet ef database update` (or let app auto-migrate)
- [ ] Verify 6 tables created:
  - [ ] CaptureItems
  - [ ] InboxLogs
  - [ ] People
  - [ ] Projects
  - [ ] Ideas
  - [ ] AdminItems

---

## Configuration

- [ ] User secrets initialized: `dotnet user-secrets init` (in ApiService)
- [ ] (Optional) Azure OpenAI endpoint + deployment name set in secrets
- [ ] OR keep empty to use stub classifier for testing

---

## Build & Test

- [ ] Solution builds: `dotnet build ActionableIdeas.slnx`
- [ ] No compilation errors
- [ ] Unit tests pass: `dotnet test ActionableIdeas.Tests`

---

## Local Run (Aspire)

- [ ] AppHost starts: `dotnet run --project ActionableIdeas.AppHost`
- [ ] No startup errors
- [ ] Wait for "Services ready" message
- [ ] Aspire Dashboard accessible: http://localhost:18888

---

## Web UI Test

- [ ] Open https://localhost:5100
- [ ] Capture form loads ("What's your big idea?")
- [ ] Type test idea: "Lunch with Sarah tomorrow"
- [ ] Click "Submit Idea"
- [ ] Success message appears
- [ ] Form clears

---

## API Test

- [ ] Swagger UI loads: https://localhost:5000/swagger
- [ ] Try-it-out on `POST /api/capture`:
  - Header: `X-User-Id: {any-guid}`
  - Body: `{ "rawText": "Test idea", "clientMessageId": "unique-id" }`
- [ ] Response: `202 Accepted`

---

## Background Processing Test

- [ ] Open Aspire Dashboard: http://localhost:18888
- [ ] Click "apiservice"
- [ ] View logs in real-time
- [ ] See: "Captured idea", "Processed CaptureItem", classification type
- [ ] Check SQL: `SELECT TOP 5 * FROM InboxLogs ORDER BY CreatedAt DESC;`
- [ ] Verify `DestinationType` is populated (Person, Project, Idea, or Admin)

---

## Inbox Log (Audit Trail) Test

- [ ] SQL query: `SELECT * FROM InboxLogs WHERE NeedsReview = 1;`
- [ ] If confidence >= 0.6: `NeedsReview = false`, item filed
- [ ] If confidence < 0.6: `NeedsReview = true`, awaiting user fix

---

## Fix Flow Test (Phase 1.5)

- [ ] (Not yet implemented; placeholder for future)
- [ ] Would call `PUT /api/capture/{captureId}/fix`
- [ ] Would correct misclassification

---

## Stub Classifier Test

- [ ] Stop app
- [ ] Ensure `AzureOpenAI:Endpoint` is empty (not set in secrets)
- [ ] Restart app
- [ ] Submit idea containing "John" or "Sarah" → should classify as `Person`
- [ ] Submit idea containing "project" or "build" → should classify as `Project`
- [ ] Verify stub works as fallback

---

## Azure OpenAI Integration (Optional)

- [ ] Have Azure OpenAI endpoint & key ready
- [ ] Set secrets: `dotnet user-secrets set "AzureOpenAI:Endpoint" "..."`
- [ ] Set secrets: `dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4-1"`
- [ ] Restart app
- [ ] Submit idea
- [ ] Verify Azure OpenAI logs show API call
- [ ] Verify classification uses actual LLM response (confidence > 0.6 typically)

---

## Code Quality

- [ ] No compilation warnings
- [ ] All unit tests green
- [ ] No SQL errors in Event Viewer
- [ ] No unhandled exceptions in Aspire logs

---

## Documentation

- [ ] README.md covers quick start
- [ ] SETUP.md has step-by-step instructions
- [ ] QUICKSTART.md has TL;DR
- [ ] spec.md documents architecture & principles
- [ ] API contract documented (POST /capture, GET /inbox, PUT /fix)

---

## Project Structure

- [ ] ActionableIdeas.slnx (solution file)
- [ ] ActionableIdeas.AppHost (Aspire orchestrator)
- [ ] ActionableIdeas.ApiService (backend)
  - [ ] Program.cs (DI, middleware)
  - [ ] Data\ActionableIdeasDbContext.cs
  - [ ] Models\ (CaptureItem, InboxLog, entities)
  - [ ] Services\ (ILlmProvider, AzureOpenAiProvider, StubLlmProvider, ClassificationService, CaptureProcessorWorker)
  - [ ] Controllers\CaptureController.cs (/api/capture, /api/capture/inbox, /api/capture/{id}/fix)
- [ ] ActionableIdeas.Web (Blazor WASM)
  - [ ] wwwroot\index.html
  - [ ] Components\Pages\Home.razor (capture form)
  - [ ] IdeaCaptureService.cs (API client)
- [ ] ActionableIdeas.ServiceDefaults (shared)
- [ ] ActionableIdeas.Tests (xUnit tests)

---

## Known Limitations (V1)

- ❌ No web inbox UI (Phase 1.5)
- ❌ No daily/weekly digests (Phase 1.5)
- ❌ No push notifications
- ❌ No voice input
- ❌ No email ingestion
- ✅ Fire-and-forget capture only
- ✅ Classification to 4 buckets only
- ✅ Stub classifier for testing
- ✅ Azure OpenAI pluggable (cost: ~$0.10–1.00 per 1000 ideas)

---

## Next Phase (1.5)

- [ ] Inbox UI (Blazor page listing classified items)
- [ ] Daily digest (scheduled Hangfire job)
- [ ] Weekly digest (scheduled job)
- [ ] Manual correction UI (show confidence scores)

---

## Next Phase (2)

- [ ] Azure deployment (Container Apps)
- [ ] CockroachDB migration POC
- [ ] CI/CD pipeline (GitHub Actions)
- [ ] Production auth (Entra ID or OAuth)

---

## Issues & Blockers

| Issue | Status | Mitigation |
|-------|--------|-----------|
| Azure OpenAI costs | ✅ OK | Use stub for dev; pay per idea in prod |
| Blazor WASM cold start | ✅ OK | Expected; pre-warm in production |
| SQL Express 2GB limit | ✅ OK | Migrate to Azure SQL or CockroachDB in Phase 2 |
| CORS (Web ↔ API) | ✅ OK | Both running locally on different ports; expected |

---

## Sign-Off

- [ ] Scaffold verified working
- [ ] All tests passing
- [ ] Ready for Phase 1.5 (inbox UI + digests)
- [ ] Ready for user testing

---

**Last Updated**: 2026-01-12  
**Owner**: bizcad  
**Status**: ✅ READY FOR DEVELOPMENT
