FROM mcr.microsoft.com/dotnet/aspnet:9.0
# --- build provenance (stamped by etc/docker/build-and-tag.ps1) ---
ARG GIT_SHA=unknown
ARG BUILD_VERSION=dev
ARG SERVICE=merchantconfiguration
COPY bin/Release/net9.0/publish/ app/
WORKDIR /app
RUN printf '{"service":"%s","version":"%s","commit":"%s"}\n' "$SERVICE" "$BUILD_VERSION" "$GIT_SHA" > /app/build-info.json
LABEL org.opencontainers.image.revision=$GIT_SHA org.opencontainers.image.version=$BUILD_VERSION com.cmibills.service=$SERVICE
ENV ASPNETCORE_URLS=https://+:44301
ENTRYPOINT ["dotnet", "CMIBills.MerchantConfiguration.dll"]