FROM node:22-bookworm-slim AS client
WORKDIR /src/client
COPY client/package.json client/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /src/api
COPY api/Task7.Api.csproj ./
RUN dotnet restore
COPY api/ ./
COPY --from=client /src/api/wwwroot/ ./wwwroot/
RUN dotnet publish -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=publish /out/ ./
USER $APP_UID
EXPOSE 10000
ENV ASPNETCORE_HTTP_PORTS=""
CMD ["sh", "-c", "exec dotnet Task7.Api.dll --urls \"http://0.0.0.0:${PORT:-10000}\""]

