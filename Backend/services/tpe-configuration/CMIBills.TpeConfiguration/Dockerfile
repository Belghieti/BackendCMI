FROM mcr.microsoft.com/dotnet/aspnet:9.0
COPY bin/Release/net9.0/publish/ app/
WORKDIR /app
ENV ASPNETCORE_URLS=https://+:44337
ENTRYPOINT ["dotnet", "CMIBills.TpeConfiguration.dll"]