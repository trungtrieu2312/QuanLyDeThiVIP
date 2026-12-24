const nhap = ['Nhập Word / Excel', 'Tải mẫu và thay hai câu ví dụ. Chọn hoặc kéo thả một tệp .docx hoặc .xlsx, tối đa 8 MB và 1.000 câu. Bấm Kiểm tra tệp để xem lỗi.'];
const mau = ['Viết câu hỏi', 'Trong Word, mỗi dòng là một đoạn tạo bằng Enter. Đánh dấu đáp án đúng bằng * trước chữ cái. Trong Excel, giữ hàng tiêu đề và điền một chữ cái vào cột Đúng. Câu tự luận để trống các lựa chọn và đáp án.'];
const de = [
  nhap, mau,
  ['Thêm vào đề', 'Bỏ chọn những câu không cần rồi bấm Thêm vào đề. Câu mới nằm ở cuối đề, không lưu vào ngân hàng. Kiểm tra loại đề và tổng điểm trước khi lưu.'],
  ['Ngân hàng & ma trận', 'Chọn môn trong Thông tin đề thi. Đánh dấu từng câu hoặc mở Tạo đề từ ma trận để chọn số câu theo chương và độ khó. Xem lại trước khi thêm hoặc thay thế.'],
  ['Nhóm câu hỏi', 'Nhập số thứ tự câu đầu và câu cuối liên tiếp, điền đoạn dẫn chung rồi bấm Gộp hoặc cập nhật nhóm.'],
  ['Phiên bản và mã đề', 'Bấm Lưu để tạo phiên bản. Mở Lịch sử phiên bản để xem hoặc khôi phục. Khi đã lưu xong, mở Trộn mã đề, chọn số mã và kiểm tra từng mã trước khi gửi duyệt.'],
];
const kho = [
  ['Chọn môn và chương', 'Chương mặc định dùng cho câu mới khi tệp không ghi tên chương. Nếu môn chưa có chương, liên hệ trưởng bộ môn.'],
  ['Thêm câu hỏi', 'Chọn độ khó Dễ, Trung bình hoặc Khó. Khi đưa câu vào đề, bạn có thể sửa điểm mặc định là 1 hoặc đặt điểm theo ma trận. Dùng Gửi duyệt khi muốn chia sẻ câu cá nhân với bộ môn.'],
  nhap, mau,
  ['Lưu vào ngân hàng', 'Kiểm tra các dòng báo trùng hoặc sai chương. Bấm Sửa để điều chỉnh, sau đó lưu các câu hợp lệ. Bạn cũng có thể đưa câu vào đề mà không lưu kho.'],
  ['Soạn đề', 'Lọc và đánh dấu câu cần dùng rồi bấm Soạn đề từ câu đã chọn. Để chọn tự động, mở Tạo đề từ ma trận.'],
];
const duyet = [
  ['Quản lý chương', 'Chọn môn phụ trách rồi thêm hoặc đổi tên chương. Giáo viên sẽ dùng các chương này khi nhập câu hỏi.'],
  ['Kiểm duyệt', 'Lọc trạng thái Chờ duyệt, bấm nội dung để xem câu và đáp án. Chọn Duyệt để chia sẻ hoặc Trả lại để giáo viên chỉnh sửa.'],
  ['Ma trận chuẩn', 'Mở Quản lý ma trận chuẩn, đặt tên, thêm các dòng theo chương và độ khó rồi lưu để giáo viên sử dụng.'],
];

export function ganHuongDan(nut, loai) {
  const hop = document.createElement('dialog');
  hop.className = 'huong-dan';
  hop.setAttribute('aria-labelledby', 'tieu-de-hd');
  hop.innerHTML = '<header><h2 id="tieu-de-hd">Hướng dẫn sử dụng</h2><form method="dialog"><button class="btn btn-secondary" aria-label="Đóng" autofocus>×</button></form></header><ol>' +
    ({ de, kho, duyet })[loai].map(([ten, moTa]) => '<li><strong>' + ten + '</strong><p>' + moTa + '</p></li>').join('') + '</ol>';
  document.body.append(hop);
  nut.onclick = () => { hop.showModal(); hop.scrollTop = 0; };
}
