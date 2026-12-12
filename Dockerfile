FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .
RUN dotnet restore AuthService/AuthService.csproj
RUN dotnet publish AuthService/AuthService.csproj -c Release -o /app

# Runtime-trin
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Install certificate support
RUN apt-get update && apt-get install -y ca-certificates \
    && rm -rf /var/lib/apt/lists/*

# Trust Vault certificate
COPY cert.pem /usr/local/share/ca-certificates/vault.crt
RUN update-ca-certificates

COPY --from=build /app .

EXPOSE 8080
ENTRYPOINT ["dotnet", "AuthService.dll"]
