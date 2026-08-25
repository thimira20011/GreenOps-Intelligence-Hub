# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files for layer caching
COPY src/GreenOps.Shared/GreenOps.Shared.csproj src/GreenOps.Shared/
COPY src/GreenOps.ResourceMonitor/GreenOps.ResourceMonitor.csproj src/GreenOps.ResourceMonitor/
COPY src/GreenOps.SciCalculator/GreenOps.SciCalculator.csproj src/GreenOps.SciCalculator/
COPY src/GreenOps.CodeAnalyzer/GreenOps.CodeAnalyzer.csproj src/GreenOps.CodeAnalyzer/
COPY src/GreenOps.Api/GreenOps.Api.csproj src/GreenOps.Api/

# Restore dependencies
RUN dotnet restore src/GreenOps.Api/GreenOps.Api.csproj

# Copy everything and build
COPY . .
RUN dotnet publish src/GreenOps.Api/GreenOps.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime (minimal image)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Create data directory for SQLite
RUN mkdir -p /app/data

COPY --from=build /app/publish .

# Non-root user for security
RUN useradd -m -u 1001 greenops && chown -R greenops:greenops /app
USER greenops

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "GreenOps.Api.dll"]
