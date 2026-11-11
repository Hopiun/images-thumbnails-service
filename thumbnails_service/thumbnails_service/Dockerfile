FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["shared_library/shared_library/shared_library.csproj", "shared_library/shared_library/"]
COPY ["thumbnails_service/thumbnails_service/thumbnails_service.csproj", "thumbnails_service/thumbnails_service/"]

RUN dotnet restore "thumbnails_service/thumbnails_service/thumbnails_service.csproj"

COPY . .
WORKDIR "/src/thumbnails_service/thumbnails_service"
RUN dotnet publish "thumbnails_service.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "thumbnails_service.dll"]
