# 🌿 GreenOps Intelligence Hub

> An automated cloud efficiency monitoring engine built with **.NET 10** and **Azure** that tracks compute resource utilization, calculates **Software Carbon Intensity (SCI)** per the Green Software Foundation specification, and uses **AI-assisted Roslyn analysis** to detect .NET performance anti-patterns — reducing compute overhead by up to 25%.

[![CI](https://github.com/thimira20011/GreenOps-Intelligence-Hub/actions/workflows/ci.yml/badge.svg)](https://github.com/thimira20011/GreenOps-Intelligence-Hub/actions)
[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Docker](https://img.shields.io/badge/Docker-Containerized-2496ED?logo=docker&logoColor=white)](https://docker.com)
[![Azure](https://img.shields.io/badge/Azure-Integrated-0078D4?logo=microsoftazure&logoColor=white)](https://azure.microsoft.com)
[![SCI](https://img.shields.io/badge/GSF-SCI%20Standard-22c55e)](https://sci-guide.greensoftware.foundation/)
[![License](https://img.shields.io/badge/License-MIT-yellow)](LICENSE)

---

## 📌 Portfolio Context

This project was built as a portfolio demonstration of green software engineering skills:

- **"Automated cloud efficiency monitoring engine"** — `ResourceMonitorService` polls Azure VM & App Service metrics via Azure SDK on a 60-second background loop
- **"Software Carbon Intensity (SCI)"** — `SciCalculatorService` implements `(E × I + M) / R` with per-region carbon intensity lookup tables
- **"AI-assisted code optimization analyzer"** — `CodeAnalyzerService` uses Roslyn to detect 6 performance anti-patterns, enriched by **LLaMA 3.3 70B via Groq API**
- **"Containerized with Docker"** — Multi-stage Dockerfile + Docker Compose with Prometheus + Grafana observability

---

## ✨ Key Features

| Feature | Description |
|---|---|
| 🔍 **Resource Monitor** | Azure SDK polls VM & App Service CPU/memory every 60s via `BackgroundService`. Includes **demo mode** — no Azure subscription needed |
| ♻️ **SCI Calculator** | Implements the [GSF SCI formula](https://sci-guide.greensoftware.foundation/) `(E × I + M) / R` with 12-region carbon intensity lookup |
| 🤖 **AI Code Analyzer** | Roslyn static analysis detects 6 .NET performance anti-patterns. AI recommendations powered by **LLaMA 3.3 70B (Groq)** |
| 📊 **Observability** | Pre-provisioned Grafana dashboards + Prometheus metrics + OpenTelemetry tracing + Serilog structured logging |
| 🐳 **Containerized** | Multi-stage Dockerfile (non-root user, health checks) + Docker Compose — full stack in one command |

---

## 🚀 Quick Start

### Option A — Docker (Recommended)

```bash
# Clone
git clone https://github.com/thimira20011/GreenOps-Intelligence-Hub.git
cd GreenOps-Intelligence-Hub

# (Optional) Add Groq API key for AI recommendations
cp .env.example .env
# Edit .env → set Groq__ApiKey=your_key

# Launch full stack
docker compose up --build
```

| Service | URL | Credentials |
|---|---|---|
| GreenOps API | http://localhost:8080 | — |
| Grafana | http://localhost:3000 | admin / greenops123 |
| Prometheus | http://localhost:9090 | — |

### Option B — Local .NET Run

```bash
cd src/GreenOps.Api

# (Optional) Set Groq API key
dotnet user-secrets set "Groq:ApiKey" "your_key_here"

dotnet run
# API runs at http://localhost:5236
```

---

## 🔌 API Endpoints

### Health
```bash
GET /health
```

### Resource Monitoring
```bash
# Get latest metrics for all resources
GET /api/resources

# Get metric for a specific resource
GET /api/resources/{resourceId}
```

### SCI Calculator
```bash
# SCI scores for all resources + aggregate stats
GET /api/sci/summary

# SCI score for a specific resource
GET /api/sci/{resourceId}

# Historical SCI scores
GET /api/sci/{resourceId}/history?limit=24
```

### AI Code Analyzer
```bash
# Analyze C# source code
POST /api/analyze
Content-Type: application/json

{
  "sourceCode": "public void Run() { var x = task.Result; Thread.Sleep(2000); }",
  "fileName": "MyService.cs"
}

# Get recent analysis history
GET /api/analyze/history?limit=50
```

**Example analyzer response:**
```json
{
  "issueCount": 2,
  "criticalCount": 2,
  "estimatedImprovementPercent": 20,
  "issues": [
    {
      "ruleId": "GO003",
      "title": "Blocking Task.Wait() or .Result call",
      "severity": "Critical",
      "aiRecommendation": "Replace .Result with await. Refactoring to async/await improves throughput by up to 20%.",
      "estimatedImprovementPercent": 20
    }
  ]
}
```

---

## 🏗️ Architecture

```
GreenOps-Intelligence-Hub/
├── src/
│   ├── GreenOps.Api/              # ASP.NET Core 10 Minimal API gateway
│   │   └── Endpoints/             # /resources, /sci, /analyze
│   ├── GreenOps.ResourceMonitor/  # Azure SDK + Demo mode + BackgroundService
│   ├── GreenOps.SciCalculator/    # GSF SCI formula engine
│   ├── GreenOps.CodeAnalyzer/     # Roslyn (6 rules) + Groq AI advisor
│   └── GreenOps.Shared/           # Domain models, EF Core DbContext, interfaces
├── infra/
│   ├── prometheus/                # Scrape configuration
│   └── grafana/                   # Provisioned datasources + dashboards
├── docs/
│   ├── azure-openai-setup.md      # Azure OpenAI setup guide
│   └── vps-deployment.md          # VPS deployment guide (Lightsail)
├── .github/workflows/ci.yml       # GitHub Actions CI
├── Dockerfile                     # Multi-stage build
├── docker-compose.yml             # Full stack orchestration
└── .env.example                   # Environment variable template
```

---

## ♻️ SCI Formula

Calculated per the [Green Software Foundation specification](https://sci-guide.greensoftware.foundation/):

```
SCI = (E × I + M) / R

  E = Energy consumed (kWh)            — from Azure Monitor metrics
  I = Carbon intensity (gCO₂eq/kWh)   — 12-region lookup table
  M = Embodied carbon (gCO₂eq)        — amortized per VM/hour
  R = Functional unit (API requests)  — estimated from CPU utilization

Result unit: gCO₂eq per API request
```

| Rating | SCI Value |
|---|---|
| 🟢 A+ | < 0.1 |
| 🟢 A | < 0.5 |
| 🟡 B | < 1.0 |
| 🟠 C | < 5.0 |
| 🔴 D | ≥ 5.0 |

---

## 🔍 Code Analysis Rules

| Rule | Issue Detected | Severity | Est. CPU/Memory Improvement |
|---|---|---|---|
| GO001 | `Thread.Sleep` in async context | 🔴 Critical | ~15% |
| GO002 | Missing `ConfigureAwait(false)` | 🟡 Warning | ~8% |
| GO003 | Blocking `.Wait()` / `.Result` | 🔴 Critical | ~20% |
| GO004 | String `+=` concatenation in loops | 🟡 Warning | ~12% |
| GO005 | Missing `using` for `IDisposable` | 🟡 Warning | ~10% |
| GO006 | Unbounded loop without cancellation | 🟡 Warning | ~5% |

---

## ☁️ Azure Mode

Switch from demo data to real Azure metrics:

```bash
# Set mode
GREENOPS_MODE=azure docker compose up

# Authenticate with DefaultAzureCredential
az login
```

Requires: **Azure Monitor Reader** role on the subscription.

---

## 🤖 AI Recommendations (Groq)

Get a free API key at [console.groq.com](https://console.groq.com) — 14,400 free requests/day.

```bash
# Local dev
dotnet user-secrets set "Groq:ApiKey" "your_key"

# Docker
echo "Groq__ApiKey=your_key" >> .env
docker compose up
```

> Without a key configured, the analyzer still works — it uses built-in expert recommendations automatically.

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10, C# 13 |
| API | ASP.NET Core 10 Minimal APIs |
| Cloud | Azure SDK (ResourceManager, Monitor.Query, Identity) |
| AI | LLaMA 3.3 70B via [Groq API](https://groq.com) |
| Code Analysis | Microsoft.CodeAnalysis (Roslyn) |
| ORM | Entity Framework Core 10 + SQLite |
| Observability | Prometheus, Grafana, OpenTelemetry, Serilog |
| Containerization | Docker (multi-stage), Docker Compose |
| CI/CD | GitHub Actions |
| Standards | [GSF Software Carbon Intensity (SCI)](https://sci-guide.greensoftware.foundation/) |

---

## 🧪 Running Tests

```bash
dotnet test GreenOps.slnx
```

---

## 📚 Documentation

- [`docs/vps-deployment.md`](docs/vps-deployment.md) — Deploy to Amazon Lightsail / any Ubuntu VPS
- [`docs/azure-openai-setup.md`](docs/azure-openai-setup.md) — Azure OpenAI setup guide
- [`.env.example`](.env.example) — All configurable environment variables

---

## 📄 License

MIT © [Thimira Niranjaya](https://github.com/thimira20011)
