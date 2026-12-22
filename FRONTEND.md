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

## Tiện ích làm việc

- Trang chủ và chuông dùng chung js/activity.js, đọc các API sẵn có theo vai trò. Chuông hiển thị tối đa 20 cập nhật gần nhất, làm mới khi vào trang chủ hoặc mở chuông. Trạng thái đã đọc lưu trên trình duyệt theo tài khoản. Đây là danh sách cập nhật theo yêu cầu, không có kết nối đẩy thời gian thực.
- Dashboard lọc các biểu đồ về đề thi theo năm học và đợt thi. Các số liệu tổng hợp ở đầu trang, người dùng và lịch sử gần đây luôn tính toàn hệ thống. Biểu đồ tháng dùng ngày tạo đề. Khi lọc, cửa sổ 12 tháng kết thúc ở tháng tạo đề gần nhất trong kết quả. Ngày kết thúc đợt thi không được coi là hạn nộp đề.
- js/tables.js xử lý sắp xếp và phân trang. Lịch sử toàn hệ thống và nhật ký hoạt động nhận từng trang từ API nên giữ thứ tự của máy chủ.
- js/pages/giaovien/studio.js quản lý tiến độ, xem trước và bản nháp tạm. Sau 600 ms không nhập liệu, nội dung được lưu vào sessionStorage theo người dùng và mã đề. Khi tải lại cùng tab, người dùng có thể khôi phục hoặc bỏ bản nháp. Nhấn Lưu để ghi lên máy chủ trước khi đóng tab hoặc đăng xuất. Không mở cùng đề ở nhiều tab để chỉnh sửa đồng thời.
- css/workspace.css định dạng trang chủ, biểu đồ, bảng và thông báo. css/editor.css dành cho soạn và duyệt đề. css/theme.css quy định chế độ tối. css/typography.css nạp Be Vietnam Pro từ thư mục fonts theo giấy phép SIL Open Font License.

## Kiểm tra sau khi sửa

Dùng dữ liệu thử nghiệm với đủ bốn vai trò. Thử chọn năm học và đợt thi, mở đề từ chuông, đổi số dòng, sắp xếp và đóng biểu mẫu có thay đổi. Khi soạn đề, thử cả hai loại câu, đổi thứ tự, chia điểm, tải lại và khôi phục. Đối chiếu nội dung sau khi lưu trên máy chủ, xem trước không kèm đáp án và kiểm tra đề trước khi gửi. Trong màn hình duyệt, kiểm tra chuyển câu và ẩn đáp án trước khi đưa ra quyết định.
