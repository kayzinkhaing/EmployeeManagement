FROM mcr.microsoft.com/dotnet/sdk:8.0

WORKDIR /app

# Copy project files
COPY . .

# Restore dependencies
RUN dotnet restore

# Expose port
EXPOSE 8080

# Run with hot reload
ENTRYPOINT ["dotnet", "watch", "run", "--urls", "http://0.0.0.0:8080"]