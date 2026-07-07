# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["DemoFactory.Functions.csproj", "./"]
RUN dotnet restore "DemoFactory.Functions.csproj"
COPY . .
RUN dotnet publish "DemoFactory.Functions.csproj" -c Release -o /home/site/wwwroot

# Runtime stage: Azure Functions .NET 10 isolated + FFmpeg
FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated10.0

# FFmpeg is required for audio conversion, video encoding and subtitle burning.
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*

ENV AzureWebJobsScriptRoot=/home/site/wwwroot \
    AzureFunctionsJobHost__Logging__Console__IsEnabled=true \
    FUNCTIONS_WORKER_RUNTIME=dotnet-isolated

COPY --from=build /home/site/wwwroot /home/site/wwwroot
