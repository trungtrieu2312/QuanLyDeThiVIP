# Quản lý đề thi VIP

Ứng dụng ASP.NET Core 8 và MySQL 8.0. Mở `QuanLyDeThiVIP.sln` trong Visual Studio 2022 và đặt **GUI** làm Startup Project.

## Cấu trúc

| Project | Trách nhiệm | Tham chiếu trực tiếp |
| --- | --- | --- |
| GUI | Trang web trong `wwwroot`, controller, xác thực HTTP, bộ lọc và ánh xạ kết quả sang HTTP | BLL, DTO |
| BLL | Kiểm tra quyền, soạn, duyệt, in, xử lý Word và Excel, điều phối các thao tác | DAL, DTO |
| DAL | Kết nối MySQL, truy vấn tham số hóa, giao dịch và đọc dữ liệu | DTO |
| DTO | Mẫu yêu cầu, kết quả và mô hình dữ liệu dùng chung | Không phụ thuộc project khác |
| Tests | Kiểm thử nghiệp vụ và nhập tệp | BLL, DTO |

Ba lớp xử lý theo thứ tự GUI → BLL → DAL. DTO là thư viện dùng chung. Ví dụ khi gửi duyệt, `GUI/Controllers/DeThiController.cs` nhận yêu cầu, `BLL/DeThiBLL.cs` kiểm tra quyền và trạng thái, `DAL/DeThiDAL.cs` cập nhật đề và lịch sử trong giao dịch.

## Quy ước đặt tên

Tên tệp C# trùng với tên lớp chính. Ví dụ, chức năng quản lý người dùng có `NguoiDungController.cs`, `NguoiDungBLL.cs`, `NguoiDungDAL.cs` và `NguoiDungDTO.cs`. Các lớp hỗ trợ nghiệp vụ nằm trong `BLL/HoTro`. Các kiểu dữ liệu dùng chung nằm trong `DTO/DuLieu`, yêu cầu gửi từ giao diện nằm trong `DTO/YeuCau`.

Tên trang và tệp JavaScript dùng tiếng Việt không dấu, viết thường, cách nhau bằng dấu gạch ngang. Ví dụ, `giaovien/soan-de.html` dùng `js/pages/giaovien/soan-de.js`. Các liên kết trang cũ được chuyển hướng trong `GUI/DuongDanCu.cs`.

## Cập nhật ngân hàng câu hỏi

Sao lưu cơ sở dữ liệu và chạy [SQL/bo-muc-ngan-hang.sql](SQL/bo-muc-ngan-hang.sql) trên MySQL 8 trước khi chạy bản này, kể cả khi vừa khôi phục từ SQL4. Script xóa cột `muc` và giữ nguyên `do_kho`. Với mẫu ma trận cũ, trưởng bộ môn mở mẫu, chọn độ khó từng dòng và lưu lại. Giáo viên cũng có thể chọn độ khó còn thiếu cho lần tạo đề hiện tại.

Ngân hàng dùng ba độ khó Dễ, Trung bình và Khó. Khi chọn thủ công, mỗi câu đưa vào đề có điểm ban đầu là 1 và có thể chỉnh sửa. Khi tạo đề từ ma trận, hệ thống dùng điểm/câu của từng dòng. Mẫu Word và Excel trong ngân hàng bỏ cột điểm. Mẫu nhập trực tiếp vào đề vẫn có điểm.

## Cấu hình lần đầu trên máy mới

1. Chọn cơ sở dữ liệu `quanlydethivip` có đủ 20 bảng của SQL4. Nếu cần khởi tạo trên máy mới, chỉ nhập bản sao lưu SQL4 vào cơ sở dữ liệu mới trống. Bản sao lưu chứa lệnh xóa bảng. Không chạy SQL5 hoặc SQL6 của bản rút gọn.
2. Nhấp phải **GUI → Manage User Secrets**. Điền chuỗi kết nối cho máy hiện tại và khóa JWT ngẫu nhiên riêng. Thay các giá trị trong ngoặc nhọn.

```json
{
  "ConnectionStrings:DefaultConnection": "Server=localhost;Port=3306;Database=quanlydethivip;Uid=<tai-khoan>;Pwd=<mat-khau>;CharSet=utf8mb4;",
  "Jwt:Key": "<khoa-ngau-nhien-rieng>"
}
```

Để tạo khóa trong PowerShell, dùng `$b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)`. Giữ bí mật khóa này. Khi triển khai, đặt biến môi trường `ConnectionStrings__DefaultConnection` và `Jwt__Key` trên máy chủ.

3. Chọn profile **http** và chạy GUI. Mở [Đăng nhập](http://localhost:5260/dang-nhap.html) hoặc [Swagger](http://localhost:5260/swagger). Nếu vừa chuyển từ bản cũ, đăng nhập lại để lấy token VIP.
4. Nếu có PDF cũ, cấu hình `KhoPdf` trỏ đến đường dẫn tuyệt đối của kho cũ, ngoài web root. Mặc định kho nằm ở `GUI/LuuTru`. SQL chỉ lưu thông tin tham chiếu tệp.

Ứng dụng dùng tài khoản hiện có. Chỉ khi môi trường Development có bảng người dùng trống và bộ môn HTTT, có thể cấu hình `DuLieuMau:MatKhau` để chủ động tạo tài khoản mẫu. Không lưu mật khẩu, khóa JWT, tệp đề hoặc bản sao lưu dữ liệu trong Git.

## Lệnh kiểm tra

Chạy từ thư mục chứa solution.

```powershell
dotnet build QuanLyDeThiVIP.sln
dotnet run --project Tests
dotnet run --project GUI --launch-profile http
```

Xem thêm [hướng dẫn giao diện](FRONTEND.md).
