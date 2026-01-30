FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution and project files
COPY ["RealTimeChat.sln", "."]
COPY ["src/RealTimeChat.Api/RealTimeChat.Api.csproj", "src/RealTimeChat.Api/"]
COPY ["src/RealTimeChat.Application/RealTimeChat.Application.csproj", "src/RealTimeChat.Application/"]
COPY ["src/RealTimeChat.Core/RealTimeChat.Core.csproj", "src/RealTimeChat.Core/"]
COPY ["src/RealTimeChat.Infrastructure/RealTimeChat.Infrastructure.csproj", "src/RealTimeChat.Infrastructure/"]

# Restore packages
RUN dotnet restore

# Copy everything else
COPY . .

# Build
WORKDIR "/src/src/RealTimeChat.Api"
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "RealTimeChat.Api.dll"]
