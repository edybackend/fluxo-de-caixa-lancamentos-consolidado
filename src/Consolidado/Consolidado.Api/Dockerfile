# Etapa 1: compila e publica a aplicação
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Consolidado/Consolidado.Api/Consolidado.Api.csproj -c Release -o /app

# Etapa 2: imagem final, só com o necessário para rodar
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Consolidado.Api.dll"]
