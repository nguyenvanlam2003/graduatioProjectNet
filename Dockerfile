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
# ✅ Tạo thư mục reports bên trong container
RUN mkdir -p /app/Reports


COPY --from=build /app/publish/* .
# copy thư mục templates excel
COPY --from=build /app/GolfService.Api/Templates ./Templates  
ENTRYPOINT ["dotnet", "GolfService.Api.dll"]