# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["SystemIntergration-VideoUploader/SystemIntergration-VideoUploader.csproj", "SystemIntergration-VideoUploader/"]
RUN dotnet restore "./SystemIntergration-VideoUploader/SystemIntergration-VideoUploader.csproj"
COPY . .
WORKDIR "/src/SystemIntergration-VideoUploader"
RUN dotnet build "./SystemIntergration-VideoUploader.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./SystemIntergration-VideoUploader.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
USER root
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends gosu \
    && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .

ENTRYPOINT ["sh", "-ec", "mkdir -p Storage/uploads Storage/metadata && chown app:app Storage/uploads Storage/metadata && chmod u+rwx Storage/uploads Storage/metadata && exec gosu app dotnet SystemIntergration-VideoUploader.dll"]