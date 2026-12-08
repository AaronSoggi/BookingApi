# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so this layer is cached until the project file changes.
COPY src/BookingApi/BookingApi.csproj src/BookingApi/
RUN dotnet restore src/BookingApi/BookingApi.csproj

COPY src/ src/
RUN dotnet publish src/BookingApi/BookingApi.csproj -c Release -o /app --no-restore

# Runtime stage: smaller image with no SDK
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Run as the non-root user built into the .NET images.
USER $APP_UID

ENTRYPOINT ["dotnet", "BookingApi.dll"]
