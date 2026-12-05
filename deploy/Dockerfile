# syntax=docker/dockerfile:1
# Builds the PaCo server (Linux) and the Windows client installer in one go.

# The build runs on the build machine's own platform (no emulation); the result is platform-neutral .NET code, so the
# same output goes into the amd64 and arm64 images (Raspberry Pi, Synology, Apple-Silicon Docker …).
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props PaCo.slnx ./
COPY src/ src/
# Embedded in the server: the USB setup script for the child's phone.
COPY tools/android/ tools/android/
RUN dotnet publish src/PaCo.Server -c Release -o /out/server \
 && dotnet publish src/PaCo.Client -c Release -o /out/client -p:EnableWindowsTargeting=true \
 && mkdir -p /out/dist /out/empty \
 && mv /out/client/PaCo.exe /out/dist/PaCo-Setup.exe \
 && sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props > /out/dist/version.txt

FROM mcr.microsoft.com/dotnet/aspnet:10.0
LABEL org.opencontainers.image.source="https://github.com/Holdi601/PaCo"       org.opencontainers.image.description="PaCo – Kindersicherung für Windows-PCs (Server)"       org.opencontainers.image.licenses="MIT"
WORKDIR /app
# Empty data directory owned by the default user 1000, so a named Docker volume is writable without preparing anything.
COPY --from=build --chown=1000:1000 /out/empty /data
COPY --from=build /out/server ./
COPY --from=build /out/dist/ ./client/
# PaCo for the child's Android phone (PaCo-Kind.apk), built by the release workflow; empty in local builds.
COPY deploy/android/ ./client/
ENV PaCo__DataDir=/data \
    PaCo__ClientPath=/app/client/PaCo-Setup.exe \
    PaCo__HttpsPort=8790 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0 \
    Logging__Console__FormatterName=simple \
    Logging__Console__FormatterOptions__TimestampFormat="yyyy-MM-dd HH:mm:ss "
VOLUME /data
EXPOSE 8790
# Runs as the non-root user given in docker-compose (owner of the data directory).
# umask 077: database, keys and screenshots are readable only by the server's own user.
ENTRYPOINT ["/bin/sh", "-c", "umask 077 && exec dotnet PaCo.Server.dll \"$@\"", "paco"]
