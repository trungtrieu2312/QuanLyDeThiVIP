# Nâng cấp quản lý đề thi

Áp dụng cho MySQL 8 đã có bảng từ sql2.sql, có hoặc chưa có cột phien_ban. Nếu đã cài các bảng khoa và phien_ban_pdf, hãy đối chiếu lịch sử nâng cấp trước khi chạy tiếp. Các lệnh ALTER TABLE của MySQL tự xác nhận thay đổi.

1. Dừng API và sao lưu MySQL cùng kho tài liệu nếu có.
2. Trong Workbench mở [gói SQL](goi-nang-cap/NangCap_GiaiDoan_1_2_3.sql), kiểm tra dòng USE rồi chạy toàn bộ một lần. Gói này bao gồm 001–004. Không chạy lại từng tệp rời hoặc sql2.sql.
3. Chạy `dotnet restore` để nạp PdfPig, sau đó `dotnet run` và tải lại trình duyệt bằng Ctrl+F5.
4. Admin vào Khoa, tạo khoa của trường. Vào Bộ môn, sửa từng bộ môn từ “Chưa phân khoa” về đúng khoa, kiểm tra người phụ trách. Tài khoản phải có vai trò Trưởng bộ môn và được gán phụ trách tại đây để duyệt.
5. Kiểm tra môn học đang hoạt động, đợt thi đang mở, tài khoản giáo viên đúng bộ môn.

## Tệp đề thi

Mặc định tệp ở LuuTru/Khoa-{id}/BM-{id}/GV-{id}/{mã riêng}/V{bản}. Tên người dùng hiển thị trên giao diện. Mã thư mục không đổi khi trùng tên hoặc đổi tên. Mỗi lần tải lên tạo bản riêng, mỗi lần gửi sẽ khóa bản đó. Khi nộp bản sửa cần chọn lại cả đáp án nếu có. Mỗi tệp tối đa 20 MB và 300 trang, không mã hóa. Nếu chạy sau IIS hoặc proxy, kiểm tra giới hạn tải lên cho cả hai tệp trong cùng yêu cầu.

Khi triển khai, đặt cấu hình KhoPdf tới thư mục bền vững ngoài wwwroot, cấp quyền đọc và ghi cho tài khoản chạy API. Sao lưu thư mục này cùng MySQL. Tệp không được đưa lên GitHub. Nếu đổi máy chủ cần chuyển cả kho tệp và giữ cấu trúc thư mục. Kiểm tra định dạng và mã băm không thay thế việc quét phần mềm độc hại.

## Kiểm thử theo vai trò

- Giáo viên tải đề và đáp án, lưu nháp. Tài khoản giáo viên khác không được đọc tệp ngay cả khi cùng bộ môn. Kiểm tra tab cũ nhận 409 khi lưu.
- Gửi đề. Trưởng bộ môn xem đề, đáp án, yêu cầu chỉnh sửa. Giáo viên tải bản mới, gửi lại. Kiểm tra lịch sử phiên bản và thử duyệt từ tab cũ. Yêu cầu duyệt phải gửi phienBan hiện tại.
- Khảo thí xem đề đã gửi, lọc năm học và học kỳ. Kiểm tra hệ thống chưa cho xuất chính thức trước khi duyệt và xác nhận đủ điều kiện. Sau khi duyệt, kiểm tra tệp xuất giống tệp đề gốc. Thử in lại và nhập lý do. Xem lịch sử in bằng tài khoản Khảo thí hoặc Admin.
- Trình xem PDF dùng tính năng của trình duyệt. Người có quyền đọc có thể lưu hoặc in từ trình xem. Lịch sử in chỉ ghi nhận thao tác qua chức năng in hoặc xuất của ứng dụng. Số bản là số được yêu cầu, chưa xác nhận với máy in.
- Đề soạn trực tuyến tiếp tục dùng quy trình cũ. Admin xem thông tin và lịch sử, không được tải nội dung đề. Khảo thí không được tải tệp đáp án.
