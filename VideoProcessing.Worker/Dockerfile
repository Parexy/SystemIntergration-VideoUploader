
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY VideoProcessing.Worker/VideoProcessing.Worker.csproj ./VideoProcessing.Worker/

RUN dotnet restore ./VideoProcessing.Worker/VideoProcessing.Worker.csproj

COPY VideoProcessing.Worker/ ./VideoProcessing.Worker/

WORKDIR /src/VideoProcessing.Worker

RUN dotnet publish VideoProcessing.Worker.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

COPY --from=build /app/publish .

ENV StorageRoot=/data

ENTRYPOINT ["dotnet", "VideoProcessing.Worker.dll"]