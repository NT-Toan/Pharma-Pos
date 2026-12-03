# Chạy web đặt thuốc

Từ thư mục gốc dự án `C:\c_sharp`, chạy lệnh sau trong PowerShell.

```powershell
dotnet run --project .\Web_CSharp\QLNT.Web\QLNT.Web.csproj
```

Web chạy tại [localhost:5186](http://localhost:5186) và dùng cơ sở dữ liệu `QLNhaThuoc` trên SQL Server. Có thể chọn máy chủ bằng biến `QLNT_SQL_SERVER` và tên cơ sở dữ liệu bằng `QLNT_DATABASE`. Hướng dẫn chuẩn bị dữ liệu nằm trong [tài liệu QLNT.Web](../../../QLNT.Web/README.md).

Thư mục ngoài chứa `WebDatThuocBUS.cs`, `WebDatThuocDAO.cs` và `QLNT.Web`. Web biên dịch hai tệp này và dùng chung các lớp dữ liệu, thuốc và khuyến mãi của dự án QLNT.
