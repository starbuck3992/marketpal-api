# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/MarketPal.Api/MarketPal.Api.csproj", "src/MarketPal.Api/"]
COPY ["src/MarketPal.Application/MarketPal.Application.csproj", "src/MarketPal.Application/"]
COPY ["src/MarketPal.Domain/MarketPal.Domain.csproj", "src/MarketPal.Domain/"]
COPY ["src/MarketPal.Infrastructure/MarketPal.Infrastructure.csproj", "src/MarketPal.Infrastructure/"]
RUN dotnet restore "src/MarketPal.Api/MarketPal.Api.csproj"

COPY . .
RUN dotnet publish "src/MarketPal.Api/MarketPal.Api.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as non-root user for security
RUN useradd -m appuser && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "MarketPal.Api.dll"]
