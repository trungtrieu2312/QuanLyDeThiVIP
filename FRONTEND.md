# Bảo trì giao diện quản lý đề thi

Chạy ứng dụng ASP.NET Core và truy cập qua HTTP hoặc HTTPS. Các trang sử dụng đường dẫn từ gốc website và ES modules nên mở trực tiếp bằng file:// sẽ không hoạt động. Không cần cài Node.js để chạy giao diện.

## Tìm tệp cần sửa

| Nội dung | Tệp trong wwwroot |
| --- | --- |
| Bố cục tĩnh của một trang | HTML theo vai trò, ví dụ admin/users.html |
| Hành vi của trang | js/pages cùng đường dẫn, ví dụ js/pages/admin/users.js |
| Gọi API và đăng nhập | js/api.js |
| Menu, tìm chức năng, header và footer | js/layout.js |
| Thông báo, hộp thoại, định dạng | js/ui.js |
| Bảng và trình bày đề thi dùng chung | js/tables.js và js/exam-view.js |
| Màu sắc, phông chữ và khoảng cách chung | css/base.css |
| Thanh bên, header, footer và bộ chọn chức năng | css/layout.css, css/header-footer.css và css/finder.css |
| Thẻ, thông báo, biểu mẫu, bảng, hộp thoại | css/components.css, css/forms.css, css/tables.css và css/dialogs.css |
| Trang chủ và thống kê, đăng nhập, đề thi | css/dashboard.css, css/auth.css và css/exams.css |
| Lớp tiện ích và quy tắc theo kích thước màn hình | css/utilities.css và css/responsive.css |

## Trang soạn đề

Trong js/pages/giaovien, exam-edit.js điều phối sự kiện và gọi API. Các mô-đun dùng chung nằm trong js/modules/de-thi. cau-hoi.js quản lý kiểu câu hỏi và tính điểm. hien-thi-cau-hoi.js dựng giao diện từng câu. kiem-tra-de.js thu thập dữ liệu và kiểm tra điều kiện lưu, gửi duyệt. Khi đổi quy tắc tính điểm, kiểm tra cả trường hợp lưu nháp và gửi duyệt.

## Thêm trang mới

1. Nạp css/icons.css và css/Style.css. Style.css chỉ quản lý thứ tự nạp các tệp CSS. Khi cần thêm tệp, đặt trước responsive.css.
2. Đặt nội dung trong main có id content. Nạp api.js, ui.js, layout.js và các tiện ích cần thiết trước script type="module" của trang.
3. Gọi BoCuc.khoiTao với tiêu đề và vai trò được phép. Chỉ gọi API khi nhận được thông tin người dùng. Thêm mục tương ứng vào TRINH_DON trong layout.js.
4. Dùng GiaoDien.moHopThoai(id), GiaoDien.dongHopThoai(id) hoặc nút data-close trỏ đến id hộp thoại. Giữ cách xử lý Escape của hộp thoại lồng nhau tại trang sử dụng.
5. Kiểm tra trên điện thoại và máy tính, bao gồm menu thu gọn, trạng thái trống, tải dữ liệu và thông báo lỗi.

## Tiện ích làm việc

- Trang chủ dùng js/activity.js để tải hoạt động và công việc theo vai trò.
- Dashboard lọc các biểu đồ về đề thi theo năm học và đợt thi. Các số liệu tổng hợp ở đầu trang, người dùng và lịch sử gần đây luôn tính toàn hệ thống. Biểu đồ tháng dùng ngày tạo đề. Khi lọc, cửa sổ 12 tháng kết thúc ở tháng tạo đề gần nhất trong kết quả. Ngày kết thúc đợt thi không được coi là hạn nộp đề.
- js/tables.js xử lý sắp xếp và phân trang. Lịch sử toàn hệ thống và nhật ký hoạt động nhận từng trang từ API nên giữ thứ tự của máy chủ.
- js/pages/giaovien/studio.js quản lý tiến độ, xem trước và bản nháp tạm. Sau 600 ms không nhập liệu, nội dung được lưu vào sessionStorage theo người dùng và mã đề. Khi tải lại cùng tab, người dùng có thể khôi phục hoặc bỏ bản nháp. Nhấn Lưu để ghi lên máy chủ trước khi đóng tab hoặc đăng xuất. Thời điểm lưu nháp trong tab và thời điểm lưu trên máy chủ được hiển thị riêng.
- css/workspace.css định dạng trang chủ, biểu đồ, bảng và bộ lọc. css/editor.css dành cho soạn và duyệt đề. css/theme.css quy định chế độ tối. css/typography.css nạp Be Vietnam Pro từ thư mục fonts theo giấy phép SIL Open Font License.

## Kiểm tra sau khi sửa

Dùng dữ liệu thử nghiệm với đủ bốn vai trò. Thử chọn năm học và đợt thi, mở đề từ trang chủ, đổi số dòng, sắp xếp và đóng biểu mẫu có thay đổi. Khi soạn đề, thử cả hai loại câu, đổi thứ tự, chia điểm, tải lại và khôi phục. Đối chiếu nội dung sau khi lưu trên máy chủ, xem trước không kèm đáp án và kiểm tra đề trước khi gửi. Trong màn hình duyệt, kiểm tra chuyển câu và ẩn đáp án trước khi đưa ra quyết định.

## Nâng cấp cơ sở dữ liệu và kiểm tra lưu đề

Chọn đúng cơ sở dữ liệu MySQL của ứng dụng và chạy `database/001_phien_ban_de_thi.sql` một lần trước khi khởi động API mới. Đề hiện có bắt đầu ở phiên bản 1. Không chạy lại tập lệnh tạo bảng.

- Khi sửa, gửi trường `phienBan` lấy từ đề đã mở trong nội dung PUT. Khi gửi duyệt, dùng `POST /api/exams/{id}/submit?phienBan=N` với phiên bản vừa lưu.
- Mở cùng một đề nháp ở hai tab. Lưu ở tab đầu rồi thử lưu ở tab thứ hai. Kiểm tra phản hồi 409, nội dung và lịch sử trên máy chủ. Nếu cần giữ cả hai bản, sao chép phần sửa ở tab thứ hai, tải lại, chọn bỏ bản nháp cũ rồi ghép thay đổi vào đề mới nhất.
- Thử làm chậm mạng, bấm Lưu và gõ thêm. Trang phải cảnh báo khi rời đi. Tải lại cùng tab và khôi phục để kiểm tra phần vừa gõ. Sau khi lưu hết thay đổi, trang không được cảnh báo nữa.

## Khi trang mất menu và dừng ở “Đang tải…”

HTML cũ gọi `Layout.init`, còn mã mới dùng `BoCuc.khoiTao`. Hãy dừng tiến trình đang chạy, cập nhật mã nguồn rồi chạy từ thư mục có `QuanLyDeThiAPI.csproj`.

```sh
git pull --ff-only origin master
dotnet run --project QuanLyDeThiAPI.csproj --no-launch-profile --urls http://localhost:5000
```

Mở `http://localhost:5000/login.html` và dùng Ctrl + F5 một lần nếu trình duyệt còn giữ bản cũ. Khi phát hành, dùng toàn bộ thư mục do `dotnet publish` tạo ra, gồm cả `wwwroot`. Giữ nguyên cấu hình kết nối và kho PDF của máy chủ.

Các trang nạp CSS và JavaScript kèm tham số phiên bản `?v=6`. Trang mới cần giữ tham số này trên đường dẫn `/js/api.js`. Máy chủ yêu cầu kiểm tra lại JS, CSS và không lưu HTML trong bộ nhớ đệm. Nếu phát hiện HTML cũ, trang chỉ tự tải lại một lần và giữ các tham số như mã đề.

## Ngân hàng, ma trận và nhóm câu

- `ngan-hang.js` dùng GET /api/kho/{mon} để lấy phần tóm tắt theo trang (20, 50, 100). POST /chon lấy chi tiết các ID đã chọn. Khi đổi bộ lọc, lựa chọn trên các trang khác vẫn còn.
- Khi bổ sung từ ma trận, gửi danh sách ID nguồn đã có trong đề qua loaiTru. Máy chủ kiểm tra lại phiên bản câu vừa chọn trước khi trả nội dung.
- Trong Soạn đề, dùng Nhóm câu hỏi để gộp một khoảng liên tiếp, sửa đoạn dẫn hoặc tách nhóm. Một câu khóa hay tự luận cố định vị trí của cả nhóm. Tự chọn đảo trong nhóm chỉ áp dụng cho nhóm được di chuyển.
- Khi mất mạng, không đóng tab trước khi nháp đã đồng bộ. Nếu báo xung đột, lưu bản sao thay vì thay thế nháp máy chủ.
- Chạy kiểm thử bằng `dotnet run --project Tests/KiemThu.csproj`. Thử thêm trường hợp đổi trưởng bộ môn khi tài khoản cũ còn đăng nhập, mất mạng rồi sửa cùng đề ở tab khác, và đủ/thiếu câu sau khi lọc trùng.
