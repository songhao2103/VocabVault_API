# ==========================================
# Stage 1: Build
# ==========================================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /src

# Copy source code and solution
COPY . .

# Restore dependencies
RUN dotnet restore VocabVault_API/VocabVault_API.csproj

# Publish API
RUN dotnet publish VocabVault_API/VocabVault_API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore


# ==========================================
# Stage 2: Runtime
# ==========================================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# ASP.NET Core listens on port 8080
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "VocabVault_API.dll"]