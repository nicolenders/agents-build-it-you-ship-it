# syntax=docker/dockerfile:1
# Build from the root of the repository: docker build -f src/Dockerfile .
FROM node:24-alpine@sha256:deb5d6677935319519001805859a80efb24b45a7e9e291f574809f3b938eba6f AS web
WORKDIR /repo/src/web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY brand/tokens.json /repo/brand/
COPY src/api/openapi.json /repo/src/api/
COPY docs/releases /repo/docs/releases
COPY src/web ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:20ea3ff66cb468380b277c332b64cf816a385e44179a11f43fbd9385de4b0f60 AS api
WORKDIR /repo/src/api
COPY src/api/global.json src/api/Directory.*.props src/api/.editorconfig ./
COPY src/api/Tracker.Api/Tracker.Api.csproj src/api/Tracker.Api/packages.lock.json Tracker.Api/
RUN dotnet restore Tracker.Api --locked-mode
COPY src/api/Tracker.Api Tracker.Api
RUN dotnet publish Tracker.Api --no-restore --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:482bca7e7729e4a3231f67968b91a9ae167943e8d9f1c9b3e8f4ec0216c3afeb
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /repo/src/web/dist ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Tracker.Api.dll"]
