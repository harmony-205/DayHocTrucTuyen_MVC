# Stage 1: Build & Publish (.NET 9 SDK)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj trước để tận dụng Docker layer cache khi restore NuGet
COPY ["DayHocTrucTuyen/DayHocTrucTuyen.csproj", "DayHocTrucTuyen/"]
RUN dotnet restore "DayHocTrucTuyen/DayHocTrucTuyen.csproj"

# Copy toàn bộ mã nguồn ứng dụng web và publish bản Release
COPY DayHocTrucTuyen/ DayHocTrucTuyen/
WORKDIR /src/DayHocTrucTuyen
RUN dotnet publish "DayHocTrucTuyen.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime (.NET 9 ASP.NET Core Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .

# Chuẩn bị thư mục lưu tệp tải lên cho user non-root mặc định của .NET 9 image
RUN mkdir -p /app/wwwroot/uploads && chown -R $APP_UID:$APP_UID /app/wwwroot/uploads
USER $APP_UID

ENTRYPOINT ["dotnet", "DayHocTrucTuyen.dll"]
