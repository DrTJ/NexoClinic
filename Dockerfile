# Builds the website. Scripts/04-deploy-app.sh does this on the server.
# To move to another .NET version, change TargetFramework in the two projects and this number together.
ARG DOTNET_VERSION=9.0
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src
COPY DAL/RoyaClinic.DAL.csproj DAL/
COPY Website/RoyaClinic.Website.csproj Website/
RUN dotnet restore Website/RoyaClinic.Website.csproj
COPY DAL DAL
COPY Website Website
# One processor at a time keeps the memory low enough for a small server. Exit code 137 means that it was not.
RUN dotnet publish Website/RoyaClinic.Website.csproj -c Release --no-restore -o /app /p:UseAppHost=false -maxcpucount:1

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}
WORKDIR /app
# curl: the health check. tzdata: appointments use the clinic's local time (TZ in the settings file).
RUN apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends curl tzdata \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app .
# Patient files, encryption keys and the database choice. 04-deploy-app.sh keeps this folder in a volume.
RUN mkdir -p /app/App_Data && chown -R $APP_UID /app/App_Data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "RoyaClinic.Website.dll"]
