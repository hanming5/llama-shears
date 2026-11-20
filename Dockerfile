# syntax=docker/dockerfile:1

ARG SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:11.0
ARG ASPNET_IMAGE=mcr.microsoft.com/dotnet/aspnet:11.0

# HUSKY=0 skips the post-restore git-hooks install. node+npm are for the
# Api.Web BundleJs MSBuild target.
FROM ${SDK_IMAGE} AS build
WORKDIR /src
ENV HUSKY=0
RUN apt-get update \
    && apt-get install -y --no-install-recommends nodejs npm \
    && rm -rf /var/lib/apt/lists/*

# Restore from the project graph only. --parents keeps each csproj in its
# source directory. Source edits then reuse this layer.
# version.json is required by Nerdbank.GitVersioning during restore.
COPY --link --parents *.slnx version.json .editorconfig **/*.csproj **/*.props **/*.targets ./
RUN dotnet restore src/LlamaShears/LlamaShears.csproj
COPY --link . .
RUN dotnet publish src/LlamaShears/LlamaShears.csproj \
    -c Release \
    --no-restore \
    -o /app/publish

# Runtime base. Debian-based aspnet — keeps the project's glibc-built
# native deps (ONNX Runtime, sqlite-vec) happy without gcompat shims.
# Layered with the tools an in-container agent shell will reach for
# (`tree`, `git`), and the apt cache is refreshed last so the agent
# doesn't have to spend a turn running `apt-get update` before it can
# install anything else.
FROM ${ASPNET_IMAGE} AS runtime-base
WORKDIR /app

# All persistent state lives under Paths:DataRoot. /data is mounted by
# compose; nothing should land outside it.
#
# The host also layers /data/appsettings.json and
# /data/appsettings.{Environment}.json on top of the bundled defaults
# (both optional, both reload-on-change). Drop a file into the mounted
# volume to override config without rebuilding.
ENV Paths__DataRoot=/data
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true
ENV DOTNET_NOLOGO=1

EXPOSE 8080

# Microsoft's ASP.NET image defaults to a non-root `app` user. The user
# wants root inside the container — flip it back.
USER root

VOLUME ["/data"]

RUN apt-get update \
    && apt-get install -y --no-install-recommends tree git \
    && rm -rf /var/lib/apt/lists/* \
    && apt-get update

# Final runtime layer — drops the publish output on top of the prepared
# base. --link keeps this copy reusable when the apt layer above changes.
FROM runtime-base AS runtime

COPY --link --from=build /app/publish ./

ENTRYPOINT ["dotnet", "LlamaShears.dll"]
