FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/Library.Domain/ src/Library.Domain/
COPY src/Library.Contracts/ src/Library.Contracts/
COPY src/Library.Service/ src/Library.Service/
RUN dotnet publish src/Library.Service/Library.Service.csproj --configuration Release --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=build /app ./
ENV Kestrel__Endpoints__Grpc__Url=http://+:8081 \
    Kestrel__Endpoints__Grpc__Protocols=Http2 \
    Kestrel__Endpoints__Health__Url=http://+:8082 \
    Kestrel__Endpoints__Health__Protocols=Http1
EXPOSE 8081 8082
HEALTHCHECK --interval=10s --timeout=3s --start-period=20s --retries=10 \
    CMD curl --fail --silent http://127.0.0.1:8082/health || exit 1
ENTRYPOINT ["dotnet", "Library.Service.dll"]
