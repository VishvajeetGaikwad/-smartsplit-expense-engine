# ═══════════════════════════════════════════
# SmartSplit — Multi-stage Docker Build
# Stage 1: Build .NET API
# Stage 2: Build Angular Frontend
# Stage 3: Runtime with nginx + .NET
# ═══════════════════════════════════════════

# ─── Stage 1: Build .NET Backend ───
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build
WORKDIR /src

# Copy solution and project files first (cache layer)
COPY SmartSplit.sln ./
COPY src/SmartSplit.Domain/SmartSplit.Domain.csproj src/SmartSplit.Domain/
COPY src/SmartSplit.Application/SmartSplit.Application.csproj src/SmartSplit.Application/
COPY src/SmartSplit.Infrastructure/SmartSplit.Infrastructure.csproj src/SmartSplit.Infrastructure/
COPY src/SmartSplit.API/SmartSplit.API.csproj src/SmartSplit.API/

RUN dotnet restore SmartSplit.sln

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/SmartSplit.API/SmartSplit.API.csproj -c Release -o /app/publish --no-restore

# ─── Stage 2: Build Angular Frontend ───
FROM node:18-alpine AS frontend-build
WORKDIR /client

COPY client/package.json client/package-lock.json ./
RUN npm ci --ignore-optional

COPY client/ ./
RUN npx ng build --configuration=production

# ─── Stage 3: Runtime ───
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Copy published .NET app
COPY --from=backend-build /app/publish .

# Copy Angular build output to serve via .NET static files
COPY --from=frontend-build /client/dist/client/browser wwwroot/

# Configure ASP.NET Core
ENV ASPNETCORE_URLS=http://+:5003
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 5003

ENTRYPOINT ["dotnet", "SmartSplit.API.dll"]
