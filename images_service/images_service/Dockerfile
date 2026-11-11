FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["shared_library/shared_library/shared_library.csproj", "shared_library/shared_library/"]
COPY ["images_service/images_service/images_service.csproj", "images_service/images_service/"]

RUN dotnet restore "images_service/images_service/images_service.csproj"

COPY . .
WORKDIR "/src/images_service/images_service"
RUN dotnet publish "images_service.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 8080
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "images_service.dll"]
