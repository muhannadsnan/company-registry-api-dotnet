# Frontend stage: build the React app into static files (web/dist).
FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

# Build stage: full SDK, restore first so the package layer is cached between builds.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json ./
COPY practice3/Practice3.Api/Practice3.Api.csproj practice3/Practice3.Api/
RUN dotnet restore practice3/Practice3.Api/Practice3.Api.csproj
COPY practice3/Practice3.Api/ practice3/Practice3.Api/
RUN dotnet publish practice3/Practice3.Api --configuration Release --no-restore --output /app

# Runtime stage: only the ASP.NET runtime and the published app, running as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY --from=web /web/dist ./wwwroot
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Practice3.Api.dll"]
