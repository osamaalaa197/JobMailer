# syntax=docker/dockerfile:1

# ---------- Stage 1: build the React frontend ----------
FROM node:20-alpine AS web-build
WORKDIR /web
COPY web/package*.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

# ---------- Stage 2: build & publish the .NET API ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api-build
WORKDIR /src
COPY api/ ./
# Overlay the freshly built SPA into wwwroot so the API can serve it (SPA fallback).
COPY --from=web-build /web/dist ./JobMailer.Api/wwwroot/
RUN dotnet restore JobMailer.Api/JobMailer.Api.csproj
RUN dotnet publish JobMailer.Api/JobMailer.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---------- Stage 3: runtime image ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=api-build /app/publish ./

# Writable folders for Data Protection keys and logs (kept out of the image).
RUN mkdir -p /app/private/keys /app/private/logs

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DataProtection__KeysPath=/app/private/keys
ENV Diagnostics__LogPath=/app/private/logs/jobmailer-.log

EXPOSE 8080
ENTRYPOINT ["dotnet", "JobMailer.Api.dll"]
