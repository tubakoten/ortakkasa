# OrtakKasa API — Render (ya da herhangi bir Docker sunucusu) için
# 1. aşama: projeyi derle
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OrtakKasa.Api.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app --no-restore

# 2. aşama: sadece çalıştırmak için gereken küçük imaj
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000
# Render, dinlenecek portu PORT ortam değişkeniyle verir (varsayılan 10000)
ENTRYPOINT ["sh", "-c", "dotnet OrtakKasa.Api.dll --urls http://0.0.0.0:${PORT:-10000}"]
