FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY StagePass.Api/StagePass.Api.csproj StagePass.Api/
RUN dotnet restore StagePass.Api/StagePass.Api.csproj
COPY StagePass.Api/ StagePass.Api/
RUN dotnet publish StagePass.Api/StagePass.Api.csproj -c Release --no-restore -o /app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "StagePass.Api.dll"]
