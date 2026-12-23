# Hướng dẫn tùy chỉnh môi trường Docker và cách Visual Studio sử dụng tệp này khi gỡ lỗi: https://aka.ms/customizecontainer

# Giai đoạn 1: Biên dịch và đóng gói ứng dụng
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Sao chép các tệp định nghĩa dự án
COPY ["API/API.csproj", "API/"]
COPY ["BLL/BLL.csproj", "BLL/"]
COPY ["DAL/DAL.csproj", "DAL/"]
COPY ["Model/Model.csproj", "Model/"]

# Khôi phục các thư viện phụ thuộc
RUN dotnet restore "API/API.csproj"

# Sao chép toàn bộ mã nguồn
COPY . .

# Biên dịch và xuất bản API để triển khai
WORKDIR /src/API
RUN dotnet publish "API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Giai đoạn 2: Chạy API
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "API.dll"]
