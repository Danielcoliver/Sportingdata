FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY sportingdata.sln ./
COPY src/SportingData.Domain/SportingData.Domain.csproj src/SportingData.Domain/
COPY src/SportingData.Application/SportingData.Application.csproj src/SportingData.Application/
COPY src/SportingData.Infrastructure/SportingData.Infrastructure.csproj src/SportingData.Infrastructure/
COPY src/SportingData.Api/SportingData.Api.csproj src/SportingData.Api/

RUN dotnet restore src/SportingData.Api/SportingData.Api.csproj

COPY . .
RUN dotnet publish src/SportingData.Api/SportingData.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000

COPY --from=build /app/publish .

ENTRYPOINT ["sh", "-c", "dotnet SportingData.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
