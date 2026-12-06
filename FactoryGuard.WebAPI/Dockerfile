FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore FactoryGuard.WebAPI/FactoryGuard.WebAPI.csproj
RUN dotnet publish FactoryGuard.WebAPI/FactoryGuard.WebAPI.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "FactoryGuard.WebAPI.dll"]
