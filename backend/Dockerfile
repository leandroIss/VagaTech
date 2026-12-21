# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/VagaTech.Domain/*.csproj src/VagaTech.Domain/
COPY src/VagaTech.Application/*.csproj src/VagaTech.Application/
COPY src/VagaTech.Infrastructure/*.csproj src/VagaTech.Infrastructure/
COPY src/VagaTech.Api/*.csproj src/VagaTech.Api/
RUN dotnet restore src/VagaTech.Api/VagaTech.Api.csproj
COPY src/ src/
RUN dotnet publish src/VagaTech.Api/VagaTech.Api.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "VagaTech.Api.dll"]
