FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build

WORKDIR /src

COPY NotificationService.csproj ./

RUN dotnet restore NotificationService.csproj

COPY . .

RUN dotnet publish NotificationService.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final

USER root

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "NotificationService.dll"]