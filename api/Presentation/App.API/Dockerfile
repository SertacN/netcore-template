# Build context = the repository root:  docker build -f api/Presentation/App.API/Dockerfile .
# Steps are ordered by how often they change: an ordinary deploy (source only) reuses
# the cached restore layer and only recompiles.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
# The image's CPU (amd64 on the server, arm64 on an Apple Silicon Mac), set by Docker itself.
ARG TARGETARCH
WORKDIR /src

# 1. Project files only: "dotnet restore" stays cached until a .csproj changes.
#    Directory.Build.props carries the version: without it every image says 1.0.0.
COPY Directory.Build.props ./
COPY api/Core/App.Domain/App.Domain.csproj api/Core/App.Domain/
COPY api/Core/App.Application/App.Application.csproj api/Core/App.Application/
COPY api/Infrastructure/App.Infrastructure/App.Infrastructure.csproj api/Infrastructure/App.Infrastructure/
COPY api/Infrastructure/App.Persistence/App.Persistence.csproj api/Infrastructure/App.Persistence/
COPY api/Presentation/App.API/App.API.csproj api/Presentation/App.API/
#    "-a": native files for this CPU's Linux only. Without it every platform's come along
#    (Windows, macOS...), about 450 MB the image never uses.
RUN dotnet restore api/Presentation/App.API/App.API.csproj -a $TARGETARCH

# 2. The source, then a Release build.
COPY api/ api/
RUN dotnet publish api/Presentation/App.API/App.API.csproj -c Release -a $TARGETARCH --no-restore -o /app/publish

# 3. The runtime image: no SDK, no source code, only the published output.
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
# Uploads and logs are volumes; the non-root user must be able to write to them.
RUN mkdir -p /app/uploads /app/logs && chown -R $APP_UID /app/uploads /app/logs
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "App.API.dll"]
