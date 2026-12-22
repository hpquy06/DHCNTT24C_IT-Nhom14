# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY LabDesk.Domain/LabDesk.Domain.csproj LabDesk.Domain/
COPY LabDesk.Application/LabDesk.Application.csproj LabDesk.Application/
COPY LabDesk.Infrastructure/LabDesk.Infrastructure.csproj LabDesk.Infrastructure/
COPY LabDesk.API/LabDesk.API.csproj LabDesk.API/
RUN dotnet restore LabDesk.API/LabDesk.API.csproj

COPY . .
WORKDIR /src/LabDesk.API
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "LabDesk.API.dll"]