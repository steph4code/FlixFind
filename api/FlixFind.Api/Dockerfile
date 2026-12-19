# Build from the repo root, because global.json and api/Directory.Packages.props live above this folder:
#   docker build -f api/FlixFind.Api/Dockerfile -t flixfind-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, from the project files alone, so Docker reuses this layer until a package changes.
COPY global.json ./
COPY api/Directory.Packages.props api/
COPY api/FlixFind.Api/FlixFind.Api.csproj api/FlixFind.Api/
COPY api/FlixFind.Ai/FlixFind.Ai.csproj api/FlixFind.Ai/
COPY api/FlixFind.Data/FlixFind.Data.csproj api/FlixFind.Data/
RUN dotnet restore api/FlixFind.Api/FlixFind.Api.csproj

COPY api/FlixFind.Api/ api/FlixFind.Api/
COPY api/FlixFind.Ai/ api/FlixFind.Ai/
COPY api/FlixFind.Data/ api/FlixFind.Data/
RUN dotnet publish api/FlixFind.Api/FlixFind.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .

# Listens on port 8080 (the .NET image default). Runs as the image's non-root "app" user.
USER $APP_UID
ENTRYPOINT ["dotnet", "FlixFind.Api.dll"]
