FROM mcr.microsoft.com/dotnet/aspnet:9.0
COPY bin/Release/net9.0/publish/ app/
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:44306
ENTRYPOINT ["dotnet", "CMIBills.AuthServer.dll"]