# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# Restore only the application project (tests are not needed in the image)
COPY Directory.Packages.props ./
COPY src/TheOfficeAPI/TheOfficeAPI.csproj ./src/TheOfficeAPI/
RUN dotnet restore src/TheOfficeAPI/TheOfficeAPI.csproj

# Copy the application source
COPY src/TheOfficeAPI/ ./src/TheOfficeAPI/

# Publish main project
RUN dotnet publish src/TheOfficeAPI/TheOfficeAPI.csproj \
    -c Release \
    -o /app/out \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Copy compiled files
COPY --from=build /app/out .

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
ENV MATURITY_LEVEL=Level0

# Expose port 8080
EXPOSE 8080

# Run as the non-root user provided by the base image
USER $APP_UID

# Entry point
ENTRYPOINT ["dotnet", "TheOfficeAPI.dll"]
