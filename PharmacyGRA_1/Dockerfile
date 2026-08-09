FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY PharmacyGRA_1.csproj ./
COPY Application/PharmacyProjectGRA.Application.csproj Application/
COPY Domain/PharmacyProjectGRA.Domain.csproj Domain/
COPY Infrastructure/PharmacyProjectGRA.Infrastructure.csproj Infrastructure/
RUN dotnet restore PharmacyGRA_1.csproj
COPY . .
RUN dotnet publish PharmacyGRA_1.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data
EXPOSE 8080
ENTRYPOINT ["dotnet", "PharmacyGRA_1.dll"]
