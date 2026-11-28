# Built on the PC by deploy.ps1; the server only runs the final image.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so package downloads are cached while only source files change.
COPY Directory.Build.props ./
COPY src/Mnemo.Domain/Mnemo.Domain.csproj src/Mnemo.Domain/
COPY src/Mnemo.Application/Mnemo.Application.csproj src/Mnemo.Application/
COPY src/Mnemo.Infrastructure/Mnemo.Infrastructure.csproj src/Mnemo.Infrastructure/
COPY src/Mnemo.Web/Mnemo.Web.csproj src/Mnemo.Web/
RUN dotnet restore src/Mnemo.Web/Mnemo.Web.csproj

COPY src/ src/
# No --no-restore here: the first restore only saw .csproj files, and the SDK adds Blazor's framework assets
# (_framework/blazor.web.js) only when it can see the .razor files. Restoring again is quick thanks to the cache.
RUN dotnet publish src/Mnemo.Web/Mnemo.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

# Chiseled = minimal Ubuntu, no shell, non-root. "extra" adds ICU and tzdata (Spanish culture, local time).
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Mnemo.Web.dll"]
