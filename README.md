# 🌿 GreenOps Intelligence Hub

> An automated cloud efficiency monitoring engine that tracks Azure compute resource utilization, calculates Software Carbon Intensity (SCI), and uses AI-assisted Roslyn analysis to optimize .NET microservices for reduced compute overhead.

[![CI](https://github.com/your-username/greenops-intelligence-hub/actions/workflows/ci.yml/badge.svg)](https://github.com/your-username/greenops-intelligence-hub/actions)
[![.NET](https://img.shields.io/badge/.NET-10.0-blueviolet)](https://dotnet.microsoft.com/)
[![Docker](https://img.shields.io/badge/Docker-Ready-blue)](https://docker.com)
[![SCI](https://img.shields.io/badge/Standard-GSF%20SCI-green)](https://sci-guide.greensoftware.foundation/)

---

## ✨ Key Features

| Feature | Description |
|---|---|
| 🔍 **Resource Monitor** | Polls Azure VM & App Service CPU/memory metrics via Azure SDK — or runs in **demo mode** with zero Azure credentials |
| ♻️ **SCI Calculator** | Implements the [GSF SCI formula](https://sci-guide.greensoftware.foundation/) `(E × I + M) / R` with regional carbon intensity data |
| 🤖 **AI Code Analyzer** | Roslyn-based static analysis detects 6 .NET performance anti-patterns; AI recommendations via Ollama (free, local) |
| 📊 **Grafana Dashboards** | Pre-provisioned real-time dashboards for sustainability, performance, and code quality telemetry |
| 🐳 **Containerized** | Multi-stage Dockerfile + Docker Compose — full stack up in one command |

---

## 🚀 Quick Start (Demo Mode — No Azure Required)

```bash
# 1. Clone
git clone https://github.com/your-username/greenops-intelligence-hub.git
cd greenops-intelligence-hub

# 2. Start everything
docker compose up --build

# 3. Access the services
#   API:        http://localhost:8080
#   Grafana:    http://localhost:3000  (admin / greenops123)
#   Prometheus: http://localhost:9090
```

### Try the API

```bash
# Health check
curl http://localhost:8080/health

# Get all resource metrics
curl http://localhost:8080/api/resources

# Get SCI scores
curl http://localhost:8080/api/sci/summary

# Analyze some C# code
curl -X POST http://localhost:8080/api/analyze \
  -H "Content-Type: application/json" \
  -d '{
    "sourceCode": "public void Process() { var result = asyncTask.Result; Thread.Sleep(1000); }",
    "fileName": "MyService.cs"
  }'
```

---

## 🏗️ Architecture

```
GreenOps-Intelligence-Hub/
├── src/
│   ├── GreenOps.Api/            # ASP.NET Core 10 Minimal API gateway
│   ├── GreenOps.ResourceMonitor/# Azure SDK + Demo mode resource polling
│   ├── GreenOps.SciCalculator/  # GSF SCI formula engine
│   ├── GreenOps.CodeAnalyzer/   # Roslyn analysis + Ollama AI advisor
│   └── GreenOps.Shared/         # Domain models, EF Core DbContext, interfaces
├── infra/
│   ├── prometheus/              # Prometheus scrape configuration
│   └── grafana/                 # Provisioned datasources + dashboards
├── .github/workflows/           # GitHub Actions CI
├── Dockerfile                   # Multi-stage build
└── docker-compose.yml           # Full stack orchestration
```

---

## ♻️ SCI Formula

The Software Carbon Intensity is calculated per the [Green Software Foundation specification](https://sci-guide.greensoftware.foundation/):

```
SCI = (E × I + M) / R

  E = Energy consumed (kWh) over the observation window
  I = Grid carbon intensity (gCO₂eq/kWh) — regional lookup table
  M = Embodied hardware carbon (gCO₂eq) — amortized per VM hour
  R = Functional unit = API requests served in the window

Result: gCO₂eq per API request
```

**SCI Ratings**: A+ (< 0.1) · A (< 0.5) · B (< 1.0) · C (< 5.0) · D (≥ 5.0)

---

## 🔍 Code Analysis Rules

| Rule | Issue | Severity | Est. Improvement |
|---|---|---|---|
| GO001 | `Thread.Sleep` in async context | 🔴 Critical | 15% |
| GO002 | Missing `ConfigureAwait(false)` | 🟡 Warning | 8% |
| GO003 | Blocking `.Wait()` / `.Result` | 🔴 Critical | 20% |
| GO004 | String `+=` in loops | 🟡 Warning | 12% |
| GO005 | Missing `using` for IDisposable | 🟡 Warning | 10% |
| GO006 | Unbounded loop, no cancellation | 🟡 Warning | 5% |

---

## 🤖 AI Recommendations (Ollama)

To enable live AI refactoring recommendations:

```bash
# Start with Ollama profile
docker compose --profile ai up

# Pull a code model (first time only, ~2GB)
docker exec greenops-ollama ollama pull llama3.2
```

Without Ollama running, the analyzer falls back gracefully to built-in recommendations.

---

## ☁️ Azure Mode

To connect to a real Azure subscription:

```bash
# Set environment variable
GREENOPS_MODE=azure docker compose up

# Authenticate (uses DefaultAzureCredential)
az login
```

Requires: Azure Monitor Reader + Contributor roles on the subscription.

---

## 🧪 Running Tests

```bash
dotnet test GreenOps.slnx
```

---

## 🛠️ Tech Stack

- **Runtime**: .NET 10, C# 13
- **API**: ASP.NET Core 10 Minimal APIs
- **Cloud**: Azure SDK (ResourceManager, Monitor.Query, Identity)
- **Code Analysis**: Microsoft.CodeAnalysis (Roslyn)
- **AI**: Ollama (local LLM — llama3.2 / codellama)
- **ORM**: Entity Framework Core 10 + SQLite
- **Observability**: Prometheus, Grafana, OpenTelemetry, Serilog
- **Containerization**: Docker (multi-stage), Docker Compose

---

## 📄 License

MIT
