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

Trong js/pages/giaovien, exam-edit.js điều phối sự kiện và gọi API. questions.js quản lý kiểu câu hỏi và tính điểm. question-view.js dựng giao diện từng câu. exam-validation.js thu thập dữ liệu và kiểm tra điều kiện lưu, gửi duyệt. Khi đổi quy tắc tính điểm, kiểm tra cả trường hợp lưu nháp và gửi duyệt.

## Thêm trang mới

1. Nạp css/icons.css và css/Style.css. Style.css chỉ quản lý thứ tự nạp các tệp CSS. Khi cần thêm tệp, đặt trước responsive.css.
2. Đặt nội dung trong main có id content. Nạp api.js, ui.js, layout.js và các tiện ích cần thiết trước script type="module" của trang.
3. Gọi Layout.init với tiêu đề và vai trò được phép. Chỉ gọi API khi nhận được thông tin người dùng. Thêm mục tương ứng vào MENU trong layout.js.
4. Dùng UI.openModal(id), UI.closeModal(id) hoặc nút data-close trỏ đến id hộp thoại. Giữ cách xử lý Escape của hộp thoại lồng nhau tại trang sử dụng.
5. Kiểm tra trên điện thoại và máy tính, bao gồm menu thu gọn, trạng thái trống, tải dữ liệu và thông báo lỗi.
