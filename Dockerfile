FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
# curl is used by the container health check. The ASP.NET runtime image does not include it.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Install Node.js
RUN curl -fsSL https://deb.nodesource.com/setup_24.x | bash - && apt-get install -y nodejs && rm -rf /var/lib/apt/lists/*

WORKDIR /src
COPY ["src/FacilityHub/facilityhub.csproj", "src/FacilityHub/"]
RUN dotnet restore "src/FacilityHub/facilityhub.csproj"
COPY . .
WORKDIR "/src/src/FacilityHub"
RUN dotnet build "facilityhub.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "facilityhub.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# Local storage writes here. Create the directory so a named volume inherits writable ownership.
RUN mkdir -p /app/uploads && chown -R $APP_UID /app/uploads

HEALTHCHECK --interval=10s --timeout=5s --start-period=40s --retries=12 \
    CMD curl -fsS http://127.0.0.1/health || exit 1
ENTRYPOINT ["dotnet", "facilityhub.dll"]
