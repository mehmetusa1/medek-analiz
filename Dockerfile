# MEDEK Analiz: React arayüzü + ASP.NET Core API tek imajda.
# Sunucuda (Render vb.) çalıştırmak için. Yerelde BASLAT.bat kullanılır.

# 1) Arayüzü derle (çıktı: /app/src/Medek.Api/wwwroot)
FROM node:22-alpine AS client
WORKDIR /app/client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

# 2) API'yi yayınla
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Medek.Api/Medek.Api.csproj src/Medek.Api/
RUN dotnet restore src/Medek.Api/Medek.Api.csproj
COPY src/Medek.Api/ src/Medek.Api/
COPY --from=client /app/src/Medek.Api/wwwroot src/Medek.Api/wwwroot
RUN dotnet publish src/Medek.Api/Medek.Api.csproj -c Release -o /out --no-restore

# 3) Çalışma imajı
FROM mcr.microsoft.com/dotnet/aspnet:10.0
# QuestPDF (PDF raporu) Linux'ta fontconfig ister
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 fonts-dejavu-core libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_ENVIRONMENT=Production \
    Database__Provider=Postgres \
    Security__SecureCookies=true \
    Security__TrustForwardedHeaders=true
# Bağlantı dizesi imaja GÖMÜLMEZ; çalışma anında ortam değişkeniyle verilir:
#   ConnectionStrings__DefaultConnection=postgresql://kullanici:parola@sunucu/veritabani
#   Seed__AdminPassword=...   Seed__TeacherPassword=...   (ilk kurulumda, en az 10 karakter)
EXPOSE 8080
# Render PORT değişkenini verir; yoksa 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Medek.Api.dll"]
