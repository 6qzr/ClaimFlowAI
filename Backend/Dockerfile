# ClaimFlow API. Build from the repository root:
#   docker build -f Backend/Dockerfile -t claimflow-api .
# The image also holds a migration bundle (/app/migrate), run once before the API starts.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
# Restore first, so this layer is cached until a project file changes.
COPY Backend/ClaimFlow.Api/ClaimFlow.Api.csproj Backend/ClaimFlow.Api/
RUN dotnet restore Backend/ClaimFlow.Api/ClaimFlow.Api.csproj
COPY Backend/ClaimFlow.Api/ Backend/ClaimFlow.Api/
RUN dotnet publish Backend/ClaimFlow.Api/ClaimFlow.Api.csproj -c Release -o /app --no-restore
# EF Core migration bundle: one executable that applies pending migrations.
RUN dotnet tool install --global dotnet-ef --version "10.*" \
 && /root/.dotnet/tools/dotnet-ef migrations bundle --project Backend/ClaimFlow.Api \
      --configuration Release --output /app/migrate

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# The base image's non-root user.
USER $APP_UID
ENTRYPOINT ["dotnet", "ClaimFlow.Api.dll"]
