# syntax=docker/dockerfile:1

# =============================================================================
# Stage 1 : Build du frontend React 19 / Vite 8 avec pnpm 12.3.4
# =============================================================================
FROM node:22-bookworm-slim AS frontend-build

ARG VITE_BASE_PATH=/stayflow/
ENV VITE_BASE_PATH=${VITE_BASE_PATH}
ENV CI=true

WORKDIR /build/frontend

RUN npm install -g pnpm@12.3.4

COPY frontend/package.json frontend/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile

COPY frontend/ ./
# vite.config.ts compile dans ../HotelReservation.Web/wwwroot/app -> /build/HotelReservation.Web/wwwroot/app
RUN pnpm run build

# =============================================================================
# Stage 2 : Restauration, compilation et publication ASP.NET Core (.NET 10)
# =============================================================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build

WORKDIR /src

COPY HotelReservation.Domain/HotelReservation.Domain.csproj HotelReservation.Domain/
COPY HotelReservation.Application/HotelReservation.Application.csproj HotelReservation.Application/
COPY HotelReservation.Infrastructure/HotelReservation.Infrastructure.csproj HotelReservation.Infrastructure/
COPY HotelReservation.Web/HotelReservation.Web.csproj HotelReservation.Web/

RUN dotnet restore HotelReservation.Web/HotelReservation.Web.csproj

COPY HotelReservation.Domain/ HotelReservation.Domain/
COPY HotelReservation.Application/ HotelReservation.Application/
COPY HotelReservation.Infrastructure/ HotelReservation.Infrastructure/
COPY HotelReservation.Web/ HotelReservation.Web/

# Remplacer wwwroot/app par le build Vite de l'étape 1
RUN rm -rf HotelReservation.Web/wwwroot/app
COPY --from=frontend-build /build/HotelReservation.Web/wwwroot/app HotelReservation.Web/wwwroot/app

RUN dotnet publish HotelReservation.Web/HotelReservation.Web.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    --no-restore

# =============================================================================
# Stage 3 : Image runtime ASP.NET Core 10 légère (non-root)
# =============================================================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl ca-certificates \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=backend-build /app/publish ./

# Vérification à la construction que le bundle SPA est bien embarqué
RUN test -f /app/wwwroot/app/index.html

USER $APP_UID

EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
    CMD curl -fsS http://127.0.0.1:8080/stayflow/api/health || exit 1

ENTRYPOINT ["dotnet", "HotelReservation.Web.dll"]
