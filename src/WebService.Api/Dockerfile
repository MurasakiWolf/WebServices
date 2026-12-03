# ---------- Etapa 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Husky (git hooks) se dispara después del restore y aquí no hay git: desactívalo.
ENV HUSKY=0

# Copia solo los .csproj primero para aprovechar la caché de capas del restore
COPY src/WebService.Domain/WebService.Domain.csproj           src/WebService.Domain/
COPY src/WebService.Persistence/WebService.Persistence.csproj src/WebService.Persistence/
COPY src/WebService.Application/WebService.Application.csproj src/WebService.Application/
COPY src/WebService.Api/WebService.Api.csproj                 src/WebService.Api/
RUN dotnet restore src/WebService.Api/WebService.Api.csproj

# Ahora sí, el código fuente
COPY src/ src/
RUN dotnet publish src/WebService.Api/WebService.Api.csproj \
    -c Release -o /app/publish --no-restore

# ---------- Etapa 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Las imágenes de .NET 8+ escuchan por defecto en el 8080 (HTTP)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# La imagen aspnet incluye el usuario "app" (UID en $APP_UID) pero NO lo activa:
# sin esta línea el proceso correría como root.
USER $APP_UID

ENTRYPOINT ["dotnet", "WebService.Api.dll"]
