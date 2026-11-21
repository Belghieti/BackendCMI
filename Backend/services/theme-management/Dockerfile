# Utiliser l'image de base .NET 9.0
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

# Utiliser l'image SDK pour la compilation
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copier le fichier NuGet config
COPY NuGet.Config /root/.nuget/NuGet/NuGet.Config

# Copier les fichiers de projet pour theme-management
COPY CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj ./CMIBills.ThemeManagement/
COPY CMIBills.ThemeManagement.Contracts/CMIBills.ThemeManagement.Contracts.csproj ./CMIBills.ThemeManagement.Contracts/

# Restaurer les dépendances
RUN dotnet restore CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj

# Copier tout le code source
COPY . .

# Compiler et publier l'application
RUN dotnet publish CMIBills.ThemeManagement/CMIBills.ThemeManagement.csproj -c Release -o /app/publish

# Image finale
FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

# Créer un utilisateur non-root
RUN adduser --disabled-password --gecos '' appuser && chown -R appuser /app
USER appuser

ENTRYPOINT ["dotnet", "CMIBills.ThemeManagement.dll"]
