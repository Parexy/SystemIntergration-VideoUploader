FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY VideoQueue.Publisher/VideoQueue.Publisher.csproj VideoQueue.Publisher/
RUN dotnet restore VideoQueue.Publisher/VideoQueue.Publisher.csproj

COPY VideoQueue.Publisher/ VideoQueue.Publisher/
RUN dotnet publish VideoQueue.Publisher/VideoQueue.Publisher.csproj \
    -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app

COPY --from=build /out .
ENTRYPOINT ["dotnet", "VideoQueue.Publisher.dll"]