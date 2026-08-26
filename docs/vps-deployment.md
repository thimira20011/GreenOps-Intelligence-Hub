# 🚀 VPS Deployment Guide (Amazon Lightsail + Ubuntu)

Full step-by-step instructions to deploy GreenOps Intelligence Hub on a VPS
and get it live for LinkedIn screenshots.

---

## Prerequisites

- Amazon Lightsail instance (Ubuntu 22.04 / 24.04)
- Your Groq API key from [console.groq.com](https://console.groq.com)
- SSH access to your VPS

---

## Step 1 — Open Firewall Ports on Lightsail

In the AWS Lightsail console:
1. Go to your **Instance → Networking tab**
2. Under **IPv4 Firewall**, click **Add rule** for each:

| Port  | Protocol | Purpose              |
|-------|----------|----------------------|
| 8080  | TCP      | GreenOps API         |
| 3000  | TCP      | Grafana Dashboard    |
| 9090  | TCP      | Prometheus (optional)|

---

## Step 2 — SSH into Your VPS

```bash
ssh ubuntu@YOUR_LIGHTSAIL_IP
```

---

## Step 3 — Install Docker

```bash
# Install Docker engine
curl -fsSL https://get.docker.com | sh

# Add your user to the docker group (no sudo needed)
sudo usermod -aG docker $USER
newgrp docker

# Verify installation
docker --version
docker compose version
```

---

## Step 4 — Clone the Repository

```bash
git clone https://github.com/thimira20011/GreenOps-Intelligence-Hub.git
cd GreenOps-Intelligence-Hub
```

---

## Step 5 — Configure Environment Variables

```bash
# Create your .env file from the example
cp .env.example .env

# Edit it with your real values
nano .env
```

Set the following inside `.env`:

```env
GREENOPS_MODE=demo
Groq__ApiKey=YOUR_GROQ_API_KEY_HERE
Groq__Model=llama-3.3-70b-versatile
```

Press `Ctrl+X` → `Y` → `Enter` to save.

---

## Step 6 — Fix the Docker Compose DB Path

The `docker-compose.yml` already mounts a volume for SQLite.
Make sure the API connection string uses the Docker path.
Run this one-liner to set it:

```bash
sed -i 's|Data Source=greenops-dev.db|Data Source=/app/data/greenops.db|g' \
  src/GreenOps.Api/appsettings.json
```

---

## Step 7 — Build and Launch Everything

```bash
# Build images and start all services in the background
docker compose up -d --build

# Watch the logs to confirm startup
docker compose logs api --tail=30 --follow
```

Press `Ctrl+C` to stop following logs. Services keep running in background.

---

## Step 8 — Verify Everything is Running

```bash
# Check all containers are healthy
docker compose ps

# Quick API health check
curl http://localhost:8080/health

# Test SCI scores
curl http://localhost:8080/api/sci/summary

# Test code analyzer (with Groq AI)
curl -X POST http://localhost:8080/api/analyze \
  -H "Content-Type: application/json" \
  -d '{
    "sourceCode": "public void Run() { var x = task.Result; Thread.Sleep(2000); }",
    "fileName": "Service.cs"
  }'
```

---

## Step 9 — Access Live Services

Replace `YOUR_LIGHTSAIL_IP` with your actual instance public IP:

| Service    | URL                                  | Credentials          |
|------------|--------------------------------------|----------------------|
| Grafana    | `http://YOUR_LIGHTSAIL_IP:3000`      | admin / greenops123  |
| API        | `http://YOUR_LIGHTSAIL_IP:8080`      | —                    |
| Health     | `http://YOUR_LIGHTSAIL_IP:8080/health` | —                  |
| Prometheus | `http://YOUR_LIGHTSAIL_IP:9090`      | —                    |

---

## 📸 Screenshots to Take for LinkedIn

| # | What to capture | URL |
|---|-----------------|-----|
| 1 | **Grafana dashboard** — real-time sustainability panel | `:3000` |
| 2 | **API health check** — shows live deployment | `:8080/health` |
| 3 | **SCI scores response** — JSON with carbon ratings | `:8080/api/sci/summary` |
| 4 | **Code analysis with AI** — issues + LLaMA recommendations | POST to `:8080/api/analyze` |
| 5 | **GitHub repo** — commit history, file structure | github.com/thimira20011/GreenOps-Intelligence-Hub |

---

## 🔄 Useful Management Commands

```bash
# Stop all services
docker compose down

# Restart a single service
docker compose restart api

# View live logs
docker compose logs -f api

# Update after a git pull
git pull
docker compose up -d --build

# Check disk usage
docker system df
```

---

## 🛑 Troubleshooting

### API won't start
```bash
docker compose logs api --tail=50
```

### Grafana shows "No data"
- Wait 30–60 seconds for Prometheus to scrape first metrics
- Check Prometheus targets: `http://YOUR_IP:9090/targets`

### Port refused
- Make sure Lightsail firewall rules are saved (Step 1)
- Verify containers are running: `docker compose ps`

### Out of disk space
```bash
docker system prune -f
```

---

## 💡 LinkedIn Post Tips

Tag these in your post for more reach:
`#dotnet` `#azure` `#greensoftware` `#cloudcomputing` `#docker` `#sustainability` `#softwaredevelopment` `#opentowork`

Mention:
- Built with **.NET 10** + **Azure SDK**
- Implements the **GSF Software Carbon Intensity (SCI)** standard
- **AI-powered** code analysis using **LLaMA 3.3 70B via Groq**
- **Containerized** with Docker, monitored with **Grafana + Prometheus**
