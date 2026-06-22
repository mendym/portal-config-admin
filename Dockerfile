# Multi-stage build for ASP.NET Core (Portal Config Admin).
# Build stage uses the full SDK; runtime image is the slimmer aspnet image.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore deps in their own layer for better caching.
COPY PortalConfigAdmin.csproj .
RUN dotnet restore

# Copy the rest and publish a self-contained release build.
COPY . .
RUN dotnet publish -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Cloud Run sets $PORT (defaults to 8080). Bind Kestrel to it.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "PortalConfigAdmin.dll"]
