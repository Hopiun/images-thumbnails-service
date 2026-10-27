FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["images_service.csproj", "./"]
RUN dotnet restore "images_service.csproj"
COPY . .
RUN dotnet publish "images_service.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV Storage__Root=/app/storage
VOLUME ["/app/storage"]

EXPOSE 8080
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "images_service.dll"]