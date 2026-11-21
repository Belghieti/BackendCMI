FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 44337

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copier les fichiers de projet
COPY ["CMIBills.TpeConfiguration/CMIBills.TpeConfiguration.csproj", "CMIBills.TpeConfiguration/"]
COPY ["CMIBills.TpeConfiguration.Contracts/CMIBills.TpeConfiguration.Contracts.csproj", "CMIBills.TpeConfiguration.Contracts/"]
COPY ["common.props", "."]

# Restaurer les dépendances
RUN dotnet restore "CMIBills.TpeConfiguration/CMIBills.TpeConfiguration.csproj"

# Copier tout le code source
COPY . .

# Compiler l'application
WORKDIR "/src/CMIBills.TpeConfiguration"
RUN dotnet build "CMIBills.TpeConfiguration.csproj" -c Release -o /app/build

# Publier l'application
FROM build AS publish
RUN dotnet publish "CMIBills.TpeConfiguration.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Créer l'image finale
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Créer le dossier des logs
RUN mkdir -p /app/Logs

ENTRYPOINT ["dotnet", "CMIBills.TpeConfiguration.dll"]