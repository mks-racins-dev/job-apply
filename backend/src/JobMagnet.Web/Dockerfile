FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/JobMagnet.Web/JobMagnet.Web.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0.1
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "JobMagnet.Web.dll"]
