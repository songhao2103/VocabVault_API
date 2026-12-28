FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY VocabVault.Gateway/VocabVault.Gateway.csproj VocabVault.Gateway/
RUN dotnet restore VocabVault.Gateway/VocabVault.Gateway.csproj
COPY VocabVault.Gateway/ VocabVault.Gateway/
RUN dotnet publish VocabVault.Gateway/VocabVault.Gateway.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "VocabVault.Gateway.dll"]