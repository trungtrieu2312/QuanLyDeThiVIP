const nhap = ['Nhập Word / Excel', 'Tải mẫu và thay hai câu ví dụ. Chọn hoặc kéo thả nhiều tệp .docx và .xlsx cùng lúc hoặc theo từng đợt. Mỗi tệp tối đa 8 MB và 1.000 câu. Bấm Kiểm tra tệp để xem lỗi.'];
const mau = ['Viết câu hỏi', 'Câu trắc nghiệm có 2–4 lựa chọn liên tiếp từ A đến D. Trong Word, mỗi dòng là một đoạn tạo bằng Enter. Đánh dấu đáp án đúng bằng * trước chữ cái. Trong Excel, giữ hàng tiêu đề và điền một chữ cái vào cột Đúng. Câu tự luận để trống A–D và cột Đúng. Nhập ý chính và điểm từng ý ở cột K của Excel hoặc sau nhãn “Hướng dẫn chấm” trong Word. Có thể bổ sung trên web trước khi gửi duyệt.'];
const de = [
  nhap, mau,
  ['Thêm vào đề', 'Bỏ chọn những câu không cần rồi bấm Thêm vào đề. Câu trùng nội dung được bỏ qua. Tổng điểm tự cập nhật theo các câu cũ và mới. Để giữ thang 10, chọn Cân theo thang điểm và nhập 10. Kiểm tra lại điểm trong hướng dẫn chấm tự luận sau khi cân.'],
  ['Phiên bản và mã đề', 'Bấm Lưu để tạo phiên bản. Mở Lịch sử phiên bản để xem hoặc khôi phục.'],
  ['Trộn mã đề', 'Sau khi lưu, chọn mã bắt đầu và số mã đề. Mở Giữ nguyên câu hỏi để chọn những câu không trộn. Bấm Tạo bộ mã, xem từng mã và tải đáp án Excel. Nếu sửa nội dung đề, hãy lưu và trộn lại trước khi gửi duyệt.'],
];
export function ganHuongDan(nut) {
  const hop = document.createElement('dialog');
  hop.className = 'huong-dan';
  hop.setAttribute('aria-labelledby', 'tieu-de-hd');
  hop.innerHTML = '<header><h2 id="tieu-de-hd">Hướng dẫn sử dụng</h2><form method="dialog"><button class="btn btn-secondary" aria-label="Đóng" autofocus>×</button></form></header><ol>' +
    de.map(([ten, moTa]) => '<li><strong>' + ten + '</strong><p>' + moTa + '</p></li>').join('') + '</ol>';
  document.body.append(hop);
  nut.onclick = () => { hop.showModal(); hop.scrollTop = 0; };
}
