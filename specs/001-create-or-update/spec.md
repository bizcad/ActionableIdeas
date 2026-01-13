# 001: Create or Update - ActionableIdeas MVP Spec

**Status**: Phase 0 - Planning  
**Date**: 2026-01-12  
**Owner**: bizcad

## Problem Statement

Users capture ideas throughout their day but lack a system to automatically organize them. Manual tagging/categorization is friction and causes abandonment.

**Solution**: One-question "What's your big idea?" form + AI-powered classification → instant filing into People, Projects, Ideas, Admin.

## Goals

1. **Fast time-to-MVP**: Deploy capture + classification in 2 weeks
2. **Zero infrastructure cost** for local dev
3. **Pluggable LLM**: Easy to swap providers (Azure OpenAI → Claude → local LLaMA)
4. **Trust mechanisms**: Audit trail, confidence scores, easy fixes
5. **Idempotent design**: Safe retries, no duplicate processing

## Architecture

### Data Flow

```
User Types Idea
    ↓
Blazor WASM form (fire-and-forget POST)
    ↓
API /capture endpoint (idempotent by ClientMessageId)
    ↓
CaptureItem saved to DB
    ↓
Enqueued to background processor
    ↓
CaptureProcessorWorker pulls from queue
    ↓
ILlmProvider.ClassifyAsync() called
    ↓
Result: ClassificationType + Confidence
    ↓
Bouncer Logic:
  if confidence >= 0.6:
    → Route to People/Projects/Ideas/Admin
  else:
    → Log as needsReview=true, ask user
    ↓
InboxLog (audit trail) updated
    ↓
Success response to UI
```

### Key Principles (from "Second Brain" design)

1. **One frictionless capture point** (Dropbox): Single form, zero taxonomy decisions at capture time
2. **AI Sorter** (Classifier): LLM decides bucket, extracts fields
3. **Form** (Schema): Minimal fields per entity (name, description, next action, etc.)
4. **Filing Cabinet** (Database): People, Projects, Ideas, Admin tables
5. **Receipt** (InboxLog): Audit trail with confidence scores
6. **Bouncer** (Confidence threshold): Prevents junk filing
7. **Tap on shoulder**: Daily/weekly digests (Phase 1.5)
8. **Fix Button**: Easy manual corrections

## Scope: V1 MVP

### Must-Have
- ✅ Capture form (single text input)
- ✅ API endpoint (fire-and-forget)
- ✅ LLM classification (pluggable provider)
- ✅ Audit trail (InboxLog table)
- ✅ Bouncer (confidence threshold)
- ✅ Database schema (4 entity tables + inbox log)
- ✅ Background processor (IHostedService)
- ✅ Unit tests (basic classification tests)

### Nice-to-Have (Phase 1.5)
- ❌ Web inbox UI (list classified items, show needsReview)
- ❌ Daily digest (scheduled summary)
- ❌ Weekly digest (weekly summary)
- ❌ Push notifications

### Out of Scope (Phase 2+)
- ❌ Voice input
- ❌ Email ingestion
- ❌ Mobile-native app (use web responsive)
- ❌ Semantic search / vector DB

## Technical Stack

| Component | Choice | Reason |
|-----------|--------|--------|
| Backend | ASP.NET Core 10 | C# preference, proven |
| Frontend | Blazor WebAssembly | Zero-cost static hosting, fire-and-forget UX |
| Database | SQL Server Express (local) | Aligned with QuestionManager, easy pivot to Azure SQL |
| LLM | Azure OpenAI (pluggable) | Microsoft alignment; stub for testing |
| Queue | In-memory (v1) → Azure Queue (production) | Minimal complexity initially |
| ORM | EF Core 10 | Entity framework, migrations, idempotency |
| Testing | xUnit | .NET standard |
| Orchestration | Aspire (local) | Copy from QuestionManager pattern |

## Database Schema

### CaptureItem
- `Id` (GUID, PK)
- `UserId` (GUID, FK)
- `ClientMessageId` (string, unique with UserId for idempotency)
- `RawText` (string, max 2000)
- `Status` (enum: New, Processing, Processed, Error)
- `CreatedAt`, `ProcessedAt`

**Indexes**:
- `(UserId, ClientMessageId)` UNIQUE
- `Status`

### InboxLog (Audit Trail / Receipt)
- `Id` (GUID, PK)
- `CaptureItemId` (GUID, FK)
- `UserId` (GUID, FK)
- `RawText` (string, max 2000)
- `DestinationType` (enum: None, Person, Project, Idea, Admin)
- `DestinationId` (GUID, nullable)
- `Confidence` (double, 0–1)
- `NeedsReview` (bool)
- `ErrorMessage` (string, nullable)
- `ProcessingAttempt` (int)
- `CreatedAt`

**Indexes**:
- `(UserId, CreatedAt)` DESC
- `NeedsReview`

### Person, Project, Idea, AdminItem
- Minimal fields per entity
- `UserId` (for multi-tenancy)
- Timestamps

## Idempotency Strategy

### Capture Endpoint
- Client sends optional `ClientMessageId` (GUID)
- Backend checks for existing `CaptureItem` with same `(UserId, ClientMessageId)`
- If exists: return existing ID (no re-process)
- If new: create and enqueue

### Background Worker
- Check `InboxLog` for existing `CaptureItemId` before processing
- If already logged: skip (idempotent consumption)
- If error: retry with exponential backoff, log attempt count

### Fix Flow
- Correction is new row in `InboxLog` (append-only)
- Old entry marked with `CorrectionFrom` reference
- Full audit trail preserved

## LLM Classification Prompt (V1)

**System Prompt** (JSON-mode, no prose):

```
You are a classification system. Classify ideas into: Person, Project, Idea, Admin.
Return ONLY valid JSON with no markdown, no prose.

{
  "type": "Person|Project|Idea|Admin",
  "confidence": 0.0-1.0,
  "fields": {
    "name": "string",
    "description": "string",
    "nextAction": "string (for Project)",
    "dueDate": "ISO8601 (for Admin)"
  }
}

Rules:
- Person: Names, contacts, relationships
- Project: Goals, deliverables, milestones
- Idea: Insights, concepts, learnings
- Admin: Tasks, reminders, housekeeping

If unsure, set confidence < 0.5 and system will ask.
```

## Configuration & Secrets

### Development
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

Store secrets in **User Secrets** (not in JSON):
```powershell
dotnet user-secrets init
dotnet user-secrets set "AzureOpenAI:Endpoint" "..."
dotnet user-secrets set "AzureOpenAI:DeploymentName" "..."
```

### Production (Azure)
Use **Azure Key Vault** + **Managed Identity**:
- API reads secrets via `DefaultAzureCredential()`
- Azure OpenAI auth via managed identity
- Connection string in Key Vault

## API Contract (OpenAPI)

### POST /api/capture
**Request**:
```json
{
  "rawText": "Your idea text...",
  "clientMessageId": "optional-uuid-for-idempotency"
}
```

**Response**: `202 Accepted`
```json
{
  "id": "uuid",
  "status": "Processing"
}
```

**Header**: `X-User-Id: {GUID}`

---

### GET /api/capture/inbox
**Response**: `200 OK`
```json
[
  {
    "captureItemId": "uuid",
    "rawText": "...",
    "destinationType": "Project",
    "confidence": 0.92,
    "needsReview": false,
    "createdAt": "2026-01-12T..."
  }
]
```

---

### PUT /api/capture/{captureId}/fix
**Request**:
```json
{
  "correctedType": "Person"
}
```

**Response**: `200 OK`

## Implementation Roadmap

### Week 1 (MVP Scaffold)
- [ ] Create solution structure (projects, csproj files)
- [ ] Set up DbContext, migrations
- [ ] Create API endpoints (capture, inbox, fix)
- [ ] Implement background worker
- [ ] Implement Azure OpenAI provider + stub

### Week 2 (Integration & Testing)
- [ ] Blazor Web form (single input)
- [ ] End-to-end testing (capture → classify → log)
- [ ] Error handling, logging
- [ ] Local deployment with Aspire

### Week 3+ (Polish & Phase 1.5)
- [ ] Daily digest job
- [ ] Web inbox UI
- [ ] Azure deployment
- [ ] CockroachDB POC

## Cost Estimates

| Component | Local | Production |
|-----------|-------|------------|
| SQL Server | Free (Express) | $20/mo (Basic tier) |
| Web hosting | Free (static) | $5/mo (Container Apps) |
| API hosting | Free (local) | $15/mo (Container Apps) |
| Azure OpenAI | $0 (stub for testing) | $0.10–1.00 per 1000 ideas |
| **Total** | **$0** | **~$40/mo + LLM usage** |

Transition to **CockroachDB** (free tier) → ~$0/mo database cost.

## References

- [NateBJones: "Why Your Brain Needs a Second Brain"](https://www.youtube.com/watch?v=0TpON5T-Sw4)
- 8 building blocks + 12 principles (see session log)
- QuestionManager architecture (Aspire, EF Core, Blazor patterns)

---

**Next Review**: 2026-01-19
