
FROM mcr.microsoft.com/dotnet/sdk:11.0.100 AS build
WORKDIR /src

COPY ["TaskApi/TaskApi.csproj", "TaskApi/"]
COPY ["TaskTracker.Core/TaskTracker.Core.csproj", "TaskTracker.Core/"]

RUN dotnet restore "TaskApi/TaskApi.csproj"

COPY . .
WORKDIR /src/TaskApi

RUN dotnet publish "TaskApi.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

USER $APP_UID

ENTRYPOINT ["sh", "-c", "export ASPNETCORE_HTTP_PORTS=${PORT:-10000}; exec dotnet TaskApi.dll"]

