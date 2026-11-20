---
name: Host targets .NET 11 RC.3
description: llama-shears is net11.0 on the 11.0.0-rc.3 go-live SDK; inbox Microsoft.Extensions packages are not explicit PackageReferences
type: project
---

The host, tests, and public libraries target `net11.0`. Analyzers stay `netstandard2.0`.

.NET 11 is still the RC.3 go-live release (`11.0.100-rc.3.26522.148` / package version `11.0.0-rc.3.26522.148`). There is no GA 11.0 SDK yet. Framework-aligned packages (`Microsoft.Data.Sqlite`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.*` that are not inbox, `System.Reflection.Metadata`) use that RC version. Container images are `mcr.microsoft.com/dotnet/sdk:11.0` and `aspnet:11.0`. GitHub Actions installs `11.0.x` with `dotnet-quality: preview`.

`Microsoft.Extensions.DependencyInjection.Abstractions`, `Logging.Abstractions`, `Options`, and `Hosting.Abstractions` are inbox on `net11.0`. Do not add them back as PackageReferences — restore warns NU1510 and will not prune them.

The container build does not use `dotnet-subset`. That tool's MSBuild locator cannot resolve `Microsoft.NET.Sdk.Web` when the only runtime is the .NET 11 RC. The Dockerfile copies the project graph with `COPY --link --parents` before `dotnet restore`.
