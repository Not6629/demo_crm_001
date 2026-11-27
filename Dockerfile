# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DemoCrm.csproj", "./"]
RUN dotnet restore "DemoCrm.csproj"
COPY . .
RUN dotnet publish "DemoCrm.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# The .NET 8 image provides the non-root "app" user via APP_UID (1654).
# SQLite needs to create and write the .db, .db-wal and .db-shm files.
RUN mkdir -p /app/data/keys \
    && chown -R ${APP_UID:-1654}:${APP_GID:-1654} /app/data \
    && chmod 775 /app/data /app/data/keys

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080

VOLUME ["/app/data"]
EXPOSE 8080
USER ${APP_UID:-1654}

ENTRYPOINT ["dotnet", "DemoCrm.dll"]
