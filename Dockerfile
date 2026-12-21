# syntax=docker/dockerfile:1

# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Pitlane.slnx ./
COPY src/Pitlane.Application/Pitlane.Application.csproj src/Pitlane.Application/
COPY src/Pitlane.Web/Pitlane.Web.csproj src/Pitlane.Web/
RUN dotnet restore src/Pitlane.Web/Pitlane.Web.csproj

COPY src/ src/
# Set by ci/build-image.sh; a plain `docker build` gets the defaults.
ARG VERSION=0.0.0-dev
ARG REVISION=
RUN dotnet publish src/Pitlane.Web/Pitlane.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app \
    -p:Version="$VERSION" \
    -p:SourceRevisionId="$REVISION"

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# All state (database, attachments) lives under /data. Owned by the non-root
# "app" user so a fresh named volume is writable.
RUN mkdir -p /data/attachments && chown -R app:app /data
VOLUME /data

COPY --from=build /app ./

ENV ASPNETCORE_HTTP_PORTS=8080 \
    PITLANE_DB_PATH=/data/pitlane.db
EXPOSE 8080

USER app
ENTRYPOINT ["dotnet", "Pitlane.Web.dll"]
