FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
EXPOSE 443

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
ENTRYPOINT ["dotnet", "facilityhub.dll"]
