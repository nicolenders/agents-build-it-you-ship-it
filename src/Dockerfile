# syntax=docker/dockerfile:1
# Build from the root of the repository: docker build -f src/Dockerfile .
FROM node:26-alpine@sha256:5f34ae846dc28d3666d2929d94301a3cf79ca946c36f467525ee869dfb171e33 AS web
WORKDIR /repo/src/web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY brand/tokens.json /repo/brand/
COPY src/api/openapi.json /repo/src/api/
COPY docs/releases /repo/docs/releases
COPY src/web ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0@sha256:d50f6bd1a60bcc7a16eb0ea542e5663a7ddba5308a35f106c53e5c4465873831 AS api
WORKDIR /repo/src/api
COPY src/api/global.json src/api/Directory.*.props src/api/.editorconfig ./
COPY src/api/Tracker.Api/Tracker.Api.csproj src/api/Tracker.Api/packages.lock.json Tracker.Api/
RUN dotnet restore Tracker.Api --locked-mode
COPY src/api/Tracker.Api Tracker.Api
RUN dotnet publish Tracker.Api --no-restore --configuration Release --output /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0@sha256:7307feb1b08419ff3d001b9f0280fbc090f5ec31f8de3caddac5b460e9e284a9
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /repo/src/web/dist ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Tracker.Api.dll"]
