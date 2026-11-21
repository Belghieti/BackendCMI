FROM jenkins/jenkins:lts

USER root

# Install .NET 9 SDK
RUN apt-get update && apt-get install -y wget apt-transport-https \
    && wget https://packages.microsoft.com/config/debian/12/packages-microsoft-prod.deb \
    && dpkg -i packages-microsoft-prod.deb \
    && apt-get update && apt-get install -y dotnet-sdk-9.0 \
    && rm -rf /var/lib/apt/lists/*

# Verify installation
RUN dotnet --info

USER jenkins
