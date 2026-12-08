FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY PowerLog.Api/PowerLog.Api.csproj PowerLog.Api/
COPY PowerLog.Core/PowerLog.Core.csproj PowerLog.Core/
COPY PowerLog.Infrastructure/PowerLog.Infrastructure.csproj PowerLog.Infrastructure/
RUN dotnet restore PowerLog.Api/PowerLog.Api.csproj

COPY . .
RUN dotnet publish PowerLog.Api/PowerLog.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "PowerLog.Api.dll"]
