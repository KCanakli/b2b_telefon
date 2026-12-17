FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Katmanlı .csproj dosyalarını önce kopyalayarak NuGet önbelleğinden yararlan
COPY backend/B2B.Domain/B2B.Domain.csproj backend/B2B.Domain/
COPY backend/B2B.Application/B2B.Application.csproj backend/B2B.Application/
COPY backend/B2B.Infrastructure/B2B.Infrastructure.csproj backend/B2B.Infrastructure/
COPY backend/B2B.API/B2B.API.csproj backend/B2B.API/

RUN dotnet restore backend/B2B.API/B2B.API.csproj

COPY backend/ backend/
RUN dotnet publish backend/B2B.API/B2B.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads/products

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet B2B.API.dll"]
