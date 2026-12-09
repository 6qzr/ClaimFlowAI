# Build context: src/api
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so package downloads are cached until a project file changes.
COPY Directory.Build.props ClaimFlow.slnx ./
COPY src/ClaimFlow.SharedKernel/*.csproj src/ClaimFlow.SharedKernel/
COPY src/Modules/ClaimFlow.Modules.Identity/*.csproj src/Modules/ClaimFlow.Modules.Identity/
COPY src/Modules/ClaimFlow.Modules.Incidents/*.csproj src/Modules/ClaimFlow.Modules.Incidents/
COPY src/Modules/ClaimFlow.Modules.Documents/*.csproj src/Modules/ClaimFlow.Modules.Documents/
COPY src/Modules/ClaimFlow.Modules.Personnel/*.csproj src/Modules/ClaimFlow.Modules.Personnel/
COPY src/Modules/ClaimFlow.Modules.Administration/*.csproj src/Modules/ClaimFlow.Modules.Administration/
COPY src/ClaimFlow.Api/*.csproj src/ClaimFlow.Api/
RUN dotnet restore src/ClaimFlow.Api/ClaimFlow.Api.csproj

COPY src/ src/
RUN dotnet publish src/ClaimFlow.Api/ClaimFlow.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# curl is only used by the container health check.
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
# The documents volume mounts here; the non-root user must own it to write uploads.
RUN mkdir -p /data/documents && chown "$APP_UID" /data/documents
# The image's built-in non-root user; the API listens on 8080.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ClaimFlow.Api.dll"]
