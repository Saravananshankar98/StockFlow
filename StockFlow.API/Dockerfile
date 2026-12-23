FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY StockFlow.Domain StockFlow.Domain
COPY StockFlow.Application StockFlow.Application
COPY StockFlow.Infrastructure StockFlow.Infrastructure
COPY StockFlow.API StockFlow.API
RUN dotnet publish StockFlow.API -c Release -o /publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
USER $APP_UID
ENTRYPOINT ["dotnet","StockFlow.API.dll"]
