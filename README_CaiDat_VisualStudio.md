# EduShare — ASP.NET Core 8 MVC + SQL Server
- **Mã đề**: 8141553
- **GVHD**: Ngô Thị Lan (`ngothilan@viu.edu.vn` - `0982.010.510`)

## Cách mở và chạy trên Visual Studio 2022
1. Giải nén file `MaNguon_WebsiteChiaSeTaiLieu_ASPNET.zip`.
2. Mở **SQL Server Management Studio (SSMS)** → mở file `database_tailieusinhvien_SQLServer.sql` → bấm **Execute (F5)** để tạo DB `TailieuSinhVienDb` và dữ liệu mẫu.
3. Mở file **`EduShareMvc.csproj`** bằng **Visual Studio 2022** (đã cài workload *ASP.NET and web development*).
4. Kiểm tra chuỗi kết nối `DefaultConnection` trong `appsettings.json`:
   - Nếu dùng **LocalDB** (có sẵn trong Visual Studio): giữ nguyên `Server=(localdb)\mssqllocaldb;...`
   - Nếu dùng **SQL Server Express**: đổi thành `Server=.\SQLEXPRESS;Database=TailieuSinhVienDb;Trusted_Connection=True;TrustServerCertificate=True;`
   - Nếu dùng **SQL Server** đăng nhập `sa`: đổi thành `Server=localhost;Database=TailieuSinhVienDb;User Id=sa;Password=MAT_KHAU_CUA_BAN;TrustServerCertificate=True;`
5. Bấm **F5** (hoặc nút Run màu xanh ▶) trên Visual Studio — trình duyệt sẽ tự mở website!

## Tài khoản đăng nhập mẫu (tự động tạo hash khi chạy lần đầu)
- **Admin**: `admin@viu.edu.vn` / mật khẩu: `Admin@123`
- **Sinh viên**: `an.nguyen@sv.viu.edu.vn` / mật khẩu: `Student@123`

## Bảo mật đã tích hợp (Mục 1.c & 2.d)
- **Chống SQL Injection**: Entity Framework Core LINQ (Parameterized Query), whitelist cột sắp xếp.
- **Chống XSS**: Razor View `@(...)` tự động HTML-encode, gắn header `X-Content-Type-Options: nosniff`.
- **Chống CSRF**: `[ValidateAntiForgeryToken]` trên tất cả action `[HttpPost]`.
- **Chống tải tệp độc hại**: Kiểm tra whitelist đuôi file (`pdf, docx, pptx`), MIME type, giới hạn 10MB, đổi tên bằng GUID, lưu ngoài `wwwroot/` (`App_Data/Uploads`).
- **Xác thực & phân quyền**: Cookie Authentication + `[Authorize(Roles = "admin")]`.
