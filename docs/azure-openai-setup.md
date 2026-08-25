# Azure OpenAI Setup Guide

This guide walks you through getting your Azure OpenAI credentials from your Azure Student account.

## Step 1 — Create an Azure OpenAI Resource

1. Go to [portal.azure.com](https://portal.azure.com)
2. Search for **"Azure OpenAI"** in the top search bar
3. Click **Create**
4. Fill in:
   - **Subscription**: Your student subscription
   - **Resource group**: Create new → `rg-greenops`
   - **Region**: `East US` (best model availability)
   - **Name**: e.g. `greenops-openai`
   - **Pricing tier**: Standard S0
5. Click **Review + Create** → **Create**

## Step 2 — Deploy a Model

1. Once the resource is created, click **Go to resource**
2. Click **Model deployments** → **Manage Deployments**
3. Click **+ New Deployment**:
   - **Model**: `gpt-4o`
   - **Deployment name**: `gpt-4o` *(must match `AzureOpenAI:DeploymentName` in config)*
   - **Tokens per minute**: 10K (student tier)
4. Click **Deploy**

## Step 3 — Get Your Credentials

1. In your Azure OpenAI resource, go to **Keys and Endpoint**
2. Copy:
   - **Endpoint** → `https://greenops-openai.openai.azure.com/`
   - **Key 1** → your API key

## Step 4 — Configure the Project

### Option A: .NET User Secrets (recommended for local dev)

```bash
cd src/GreenOps.Api
dotnet user-secrets init
dotnet user-secrets set "AzureOpenAI:Endpoint" "https://YOUR-RESOURCE.openai.azure.com/"
dotnet user-secrets set "AzureOpenAI:DeploymentName" "gpt-4o"
dotnet user-secrets set "AzureOpenAI:ApiKey" "YOUR_KEY_HERE"
```

### Option B: Environment Variables

```powershell
$env:AzureOpenAI__Endpoint = "https://YOUR-RESOURCE.openai.azure.com/"
$env:AzureOpenAI__DeploymentName = "gpt-4o"
$env:AzureOpenAI__ApiKey = "YOUR_KEY_HERE"
dotnet run --project src/GreenOps.Api
```

### Option C: Docker Compose

Create a `.env` file from `.env.example` and fill in your values:
```bash
cp .env.example .env
# Edit .env with your credentials
docker compose up --build
```

## Step 5 — Test It

```bash
curl -X POST http://localhost:5000/api/analyze \
  -H "Content-Type: application/json" \
  -d '{
    "sourceCode": "public void Run() { var x = SomeTask().Result; Thread.Sleep(2000); }",
    "fileName": "MyService.cs"
  }'
```

You should see `aiRecommendation` fields populated with GPT-4o suggestions.

> **Note**: If Azure OpenAI is not configured, the analyzer still works perfectly —
> it falls back to built-in expert recommendations automatically.
