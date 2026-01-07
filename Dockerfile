# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy toàn bộ mã nguồn và build
COPY . ./
RUN dotnet publish /app/GolfService.Api/ -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

# Mở cổng và chạy ứng dụng
EXPOSE 7145

COPY --from=build /app/publish/* .
ENTRYPOINT ["dotnet", "GolfService.Api.dll"]