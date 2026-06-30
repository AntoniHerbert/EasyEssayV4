# ====== BUILD STAGE ======
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files first (for layer caching)
COPY EasyEssay.sln ./
COPY src/EasyEssay.Domain/EasyEssay.Domain.csproj src/EasyEssay.Domain/
COPY src/EasyEssay.Application/EasyEssay.Application.csproj src/EasyEssay.Application/
COPY src/EasyEssay.Infrastructure/EasyEssay.Infrastructure.csproj src/EasyEssay.Infrastructure/
COPY src/EasyEssay.Api/EasyEssay.Api.csproj src/EasyEssay.Api/
RUN dotnet restore

# Copy everything and build
COPY . .
RUN dotnet publish src/EasyEssay.Api/EasyEssay.Api.csproj -c Release -o /app/publish --no-restore

# ====== RUNTIME STAGE ======
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "EasyEssay.Api.dll"]
