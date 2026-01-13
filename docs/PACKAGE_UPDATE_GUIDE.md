# Package Update Checking Guide for .NET Projects

**Date**: 2026-01-13  
**Context**: Checking for NuGet package updates in Visual Studio, VS Code, and CLI

---

## 🔍 How to Check for Package Updates

### **Method 1: Visual Studio (Easiest & Most Visual)**

1. **Open NuGet Package Manager**:
   - Right-click Solution → "Manage NuGet Packages for Solution"
   - OR: Tools → NuGet Package Manager → Manage NuGet Packages for Solution

2. **View Updates Tab**:
   - Click "Updates" tab
   - Shows all packages with available updates
   - Green checkboxes indicate "latest" versions
   - Shows "Nearest version" if not all can be updated together

3. **Select & Update**:
   - Select packages you want to update
   - Click "Update"
   - Choose version (usually latest recommended)
   - Click "OK"

**Pros**: Visual, shows dependency conflicts, groups by project  
**Cons**: Only works in Visual Studio

---

### **Method 2: Visual Studio Code (CLI via Terminal)**

**Check for outdated packages**:
```powershell
cd g:\repos\ActionableIdeas
dotnet outdated
```

**Requirements**: Install dotnet-outdated tool first:
```powershell
dotnet tool install -g dotnet-outdated-tool
```

**Shows**:
- Current version vs latest version
- Color-coded (green = up-to-date, yellow = update available, red = major update)
- Works cross-platform

---

### **Method 3: NuGet CLI (Direct Package Queries)**

**Check single package**:
```powershell
dotnet package search Microsoft.EntityFrameworkCore.SqlServer --exact
```

**Update single package**:
```powershell
cd ActionableIdeas.ApiService
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 10.0.2
```

**Update all packages in project**:
```powershell
cd ActionableIdeas.ApiService
dotnet package update
```

---

### **Method 4: Project File Inspection**

**Manual way** - examine csproj files:
```xml
<!-- View current versions -->
<PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.1" />
```

Then visit [nuget.org](https://www.nuget.org/) to search for latest versions.

---

## 🚀 Recommended Workflow

### **For ActionableIdeas Project**:

```powershell
# 1. Check what's outdated
cd g:\repos\ActionableIdeas
dotnet outdated

# 2. Update specific project's packages
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 10.0.2

# 3. Build to verify no breaking changes
dotnet build ActionableIdeas.slnx

# 4. Test
dotnet test ActionableIdeas.Tests

# 5. If all good, commit changes
git add .
git commit -m "Update NuGet packages to latest versions"
```

---

## 📋 Update Strategy for Aspire Projects

1. **Minor versions (10.0 → 10.1)**: Usually safe, backward compatible
2. **Patch versions (10.0.1 → 10.0.2)**: Always safe, bug fixes and security
3. **Major versions (10 → 11)**: Requires testing, may have breaking changes

**Recommendation for ActionableIdeas**:
- Update patch versions immediately (security fixes)
- Update minor versions monthly
- Plan major version upgrades when LTS change (every 2 years)

---

## 🔧 Scripting Package Checks (PowerShell)

Create `scripts/check-updates.ps1`:

```powershell
param(
    [switch]$Interactive = $false
)

Write-Host "Checking for NuGet package updates..." -ForegroundColor Cyan

# Requires: dotnet tool install -g dotnet-outdated-tool
dotnet outdated

if ($Interactive) {
    Read-Host "Press Enter to update packages or Ctrl+C to cancel"
    dotnet package update --interactive
}
```

**Usage**:
```powershell
.\scripts\check-updates.ps1               # Just check
.\scripts\check-updates.ps1 -Interactive  # Check and update interactively
```

---

## 📊 Current ActionableIdeas Package Status (2026-01-13)

All packages updated to latest stable versions:

| Package | Current | Latest | Status |
|---------|---------|--------|--------|
| Azure.Identity | 1.15.0 | 1.15.0 | ✅ Current |
| Microsoft.EntityFrameworkCore.* | 10.0.1 | 10.0.1 | ✅ Current |
| Microsoft.AspNetCore.* | 10.0.13 | 10.0.13 | ✅ Current |
| OpenTelemetry.* | 1.14.0 | 1.14.0 | ✅ Current |
| Microsoft.Extensions.* | 10.0.1-17 | Latest | ✅ Current |

---

## ⚠️ Important Notes

- **No separate Authentication.Cookies in .NET 10**: It's built into ASP.NET Core
- **Keep packages in sync**: Use same version for related packages (e.g., all OpenTelemetry = 1.14.0)
- **LTS Alignment**: All packages aligned with .NET 10 LTS (supported through 11/10/2028)
- **NuGet.org**: Always check [nuget.org](https://www.nuget.org/) for latest before updating

---

## Next Update Cadence

- ✅ Patch versions (10.0.1 → 10.0.2): Monthly security checks
- ✅ Minor versions (10.0 → 10.1): Quarterly
- 📅 Major versions (10 → 11): Planning phase (expected Nov 2026)

---

**Reference**: See `specs/ASPIRE_BEST_PRACTICES.md` for dependency management best practices.
