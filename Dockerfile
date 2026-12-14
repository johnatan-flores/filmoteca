# syntax=docker/dockerfile:1
# Imagem de produção da Filmoteca: Angular + API .NET num único container

# ---------- 1) Front: build de produção do Angular ----------
FROM node:lts-alpine AS front
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# ---------- 2) API: publish do .NET ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/Filmoteca.Api/Filmoteca.Api.csproj backend/Filmoteca.Api/
RUN dotnet restore backend/Filmoteca.Api/Filmoteca.Api.csproj
COPY backend/ backend/
RUN dotnet publish backend/Filmoteca.Api/Filmoteca.Api.csproj -c Release -o /app/publish --no-restore

# ---------- 3) Imagem final: só o runtime (menor e mais segura) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=api /app/publish ./
COPY --from=front /src/frontend/dist/frontend/browser ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Roda sem privilégios de root
USER $APP_UID
ENTRYPOINT ["dotnet", "Filmoteca.Api.dll"]
