# ActionableIdeas - AI Second Brain MVP

A minimal, zero-cost-optimized "second brain" system for capturing ideas and automatically organizing them using AI classification.

## Quick Start

### Local Development (Windows + SQL Express)

1. **Setup database**:
   ```powershell
   # Connection string in appsettings.Development.json is pre-configured for SQL Express
   # Database will be auto-migrated on startup
   ```

2. **Configure Azure OpenAI** (optional):
   ```powershell
   # In appsettings.Development.json, set your Azure OpenAI endpoint and deployment name
   # If not configured, the system uses a stub classifier for testing
   ```

3. **Run the AppHost** (orchestrates Web + API + DB):
   ```powershell
   cd ActionableIdeas
   dotnet run --project ActionableIdeas.AppHost
   ```

4. **Open in browser**:
   - Web UI: https://localhost:5100
   - API Swagger: https://localhost:5000/swagger
   - Aspire Dashboard: http://localhost:18888

### Architecture Overview

```
┌─────────────────────┐
│  Blazor WASM        │
│  (one-question      │
│   capture form)     │
└──────────┬──────────┘
           │
           │ fire-and-forget POST
           │
    ┌──────▼──────────┐
    │  API Service    │
    │  /api/capture   │
    └──────┬──────────┘
           │
      ┌────▼────┐
      │  Queue  │
      └────┬────┘
           │
┌──────────▼──────────────┐
│ CaptureProcessorWorker  │
│ (background service)    │
└──────────┬──────────────┘
           │
      ┌────▼────────────────┐
      │ LLM Classification  │
      │ (Azure OpenAI or    │
      │  Stub for testing)  │
      └────┬────────────────┘
           │
    ┌──────▼─────────────┐
    │ Inbox Log (audit)  │
    │ People, Projects,  │
    │ Ideas, Admin       │
    │ (SQL Database)     │
    └────────────────────┘
```

## V1 Scope

- ✅ Single-input "What's your big idea?" capture form
- ✅ Fire-and-forget API endpoint (`POST /api/capture`)
- ✅ Pluggable LLM provider (Azure OpenAI + Stub)
- ✅ Automatic classification (Person, Project, Idea, Admin)
- ✅ Audit trail / inbox log (receipt mechanism)
- ✅ Bouncer logic (confidence threshold, needs-review flagging)
- ❌ Daily/weekly digests (Phase 1.5)
- ❌ Web inbox UI for reviewing classifications (Phase 1.5)

## Project Structure

```
ActionableIdeas/
├── ActionableIdeas.AppHost/              # Aspire orchestrator
├── ActionableIdeas.ApiService/           # Backend API (EF Core, services)
│   ├── Models/                           # CaptureItem, InboxLog, entities
│   ├── Data/                             # DbContext, migrations
│   ├── Services/                         # ILlmProvider, ClassificationService
│   ├── Controllers/                      # API endpoints
│   └── Program.cs                        # DI setup, configuration
├── ActionableIdeas.Web/                  # Blazor WebAssembly frontend
│   ├── Components/                       # Razor pages/components
│   └── IdeaCaptureService.cs             # API client
├── ActionableIdeas.ServiceDefaults/      # Shared Aspire setup
├── ActionableIdeas.Tests/                # Unit tests (xUnit)
└── ActionableIdeas.slnx                  # Solution file
```

## Configuration

### Local (appsettings.Development.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=DESKTOP-NIBJESD\\SQLEXPRESS;..."
  },
  "AzureOpenAI": {
    "Endpoint": "https://your-resource.openai.azure.com/",
    "DeploymentName": "gpt-4-1"
  }
}
```

Use **User Secrets** for sensitive values:
```powershell
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://..."
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4-1"
```

## API Contract

### Capture an Idea
```
POST /api/capture
Header: X-User-Id: {GUID}
Body: {
  "rawText": "Your idea text...",
  "clientMessageId": "optional-idempotency-key"
}

Response: 202 Accepted
Location: /api/capture/inbox/{captureId}
```

### Get Inbox Log
```
GET /api/capture/inbox
Header: X-User-Id: {GUID}

Response: [
  {
    "captureItemId": "...",
    "rawText": "...",
    "destinationType": "Project|Person|Idea|Admin",
    "confidence": 0.95,
    "needsReview": false,
    "createdAt": "2026-01-12T..."
  }
]
```

### Fix a Classification
```
PUT /api/capture/{captureId}/fix
Header: X-User-Id: {GUID}
Body: {
  "correctedType": "Person"
}

Response: 200 OK
```

## LLM Provider Interface

Pluggable design: implement `ILlmProvider` to swap classifiers.

```csharp
public interface ILlmProvider
{
    Task<ClassificationResult> ClassifyAsync(string rawText, Guid userId);
}

public class ClassificationResult
{
    public ClassificationType Type { get; set; }
    public double Confidence { get; set; }
    public Dictionary<string, object?> ExtractedFields { get; set; }
}
```

### Prompt Design (API Contract Style)

Treats the LLM prompt as an API:
- Fixed input and output schema
- JSON-only response
- Confidence score for validation
- No free-form prose

### Adding a New Provider

1. Implement `ILlmProvider`
2. Register in `Program.cs`:
   ```csharp
   builder.Services.AddScoped<ILlmProvider>(sp =>
       new MyCustomProvider(config, logger)
   );
   ```

## Database Schema

### Core Tables
- **CaptureItem**: Raw input, idempotent by `(UserId, ClientMessageId)`
- **InboxLog**: Audit trail, confidence score, needs-review flag
- **Person, Project, Idea, AdminItem**: Classified destinations

### Idempotency
- Capture endpoint accepts `ClientMessageId` for exactly-once semantics
- Worker checks for existing `InboxLog` before re-processing
- Fix/corrections are append-only in logs

## Next Steps (Phase 1.5)

1. **Daily Digest**:
   - Scheduled job (Hangfire or Quartz.NET)
   - Queries active projects, recent ideas, follow-ups
   - Calls LLM to summarize
   - Store + push to UI

2. **Inbox UI** (Blazor page):
   - List classified items
   - Flag/review `needsReview=true` items
   - One-click fix button

3. **Deployment to Azure**:
   - Migrate to Azure SQL (from SQL Express)
   - Deploy API and Web via Container Apps
   - Use Managed Identity for Azure OpenAI auth

## Cost Optimization

- **Zero infrastructure cost** for local dev (SQL Express)
- **Minimal LLM calls**: one classification per idea (no retry loops)
- **Stub classifier** for testing (no API calls)
- **Simple memory queue** (can swap for Azure Queue later)
- **Single Blazor WASM app** (no server, static hosting only)

## References

- Inspired by: "Why Your Brain Needs a Second Brain" (Nate B. Jones)
- 12 principles of system design captured in [/specs/001-create-or-update/spec.md]
- Architecture patterns from QuestionManager (Aspire + EF Core)

---

**Status**: V1 MVP (Capture + Classification only)  
**Last Updated**: 2026-01-12  
**Owner**: bizcad
