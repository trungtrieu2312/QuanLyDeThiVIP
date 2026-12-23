import { TRAC_NGHIEM, toiDaHaiSoLe } from './cau-hoi.js';
const $ = (id) => document.getElementById(id);
const cacTruong = ['title', 'subject', 'period', 'duration', 'total', 'notes', 'type'];
const khoa = (nguoiDung, id) => `exam-draft:${nguoiDung.id}:${id || 'new'}`;
export function chupNoiDung(danhSachCauHoi) {
  return JSON.stringify([cacTruong.map((f) => $('f-' + f).value), danhSachCauHoi]);
}
export function luuNhap(nguoiDung, id, danhSachCauHoi, phienBan) {
  const duLieu = Object.fromEntries(cacTruong.map((f) => [f, $('f-' + f).value]));
  try {
    sessionStorage.setItem(
      khoa(nguoiDung, id),
      JSON.stringify({ data: duLieu, questions: danhSachCauHoi, phienBan, time: Date.now() }),
    );
    $('saved').textContent = 'Nháp trong tab · ' + new Date().toLocaleTimeString('vi-VN');
  } catch {
    $('saved').textContent = 'Không thể lưu trong tab. Hãy bấm Lưu.';
  }
}
export function xoaNhap(nguoiDung, id) {
  try {
    sessionStorage.removeItem(khoa(nguoiDung, id));
  } catch {
    // Trình duyệt có thể chặn bộ nhớ trong tab.
  }
}
export async function khoiPhucNhap(nguoiDung, id) {
  let banNhap;
  try {
    banNhap = JSON.parse(sessionStorage.getItem(khoa(nguoiDung, id)));
  } catch {
    $('saved').textContent = 'Không đọc được bản nháp trong tab.';
    return;
  }
  if (!banNhap) return;
  const { data: duLieu, questions: danhSachCauHoi, time: thoiGian, phienBan } = banNhap;
  const thanhCong = await GiaoDien.xacNhan({
    explicit: true,
    title: 'Khôi phục bản nháp?',
    message: `Có bản nháp từ ${GiaoDien.dinhDangNgayGio(thoiGian)}. Khôi phục để tiếp tục soạn? Hãy kiểm tra nội dung trước khi lưu lên máy chủ.`,
    confirmText: 'Khôi phục',
    cancelText: 'Bỏ bản nháp',
  });
  if (!thanhCong) {
    xoaNhap(nguoiDung, id);
    return;
  }
  cacTruong.forEach((f) => ($('f-' + f).value = duLieu[f]));
  $('saved').textContent = 'Đã khôi phục · Chưa lưu lên máy chủ';
  return { questions: danhSachCauHoi, phienBan };
}
export function kiemTra(cauHoi) {
  if (!cauHoi.content.trim()) return 'Thiếu nội dung';
  if (
    !cauHoi.score.toString().trim() ||
    !Number.isFinite(+cauHoi.score) ||
    cauHoi.score < 0 ||
    cauHoi.score > 100 ||
    !toiDaHaiSoLe(+cauHoi.score)
  )
    return 'Điểm không hợp lệ';
  if (cauHoi.questionType === TRAC_NGHIEM) {
    if (cauHoi.options.length < 2 || cauHoi.options.some((dapAn) => !dapAn.content.trim()))
      return 'Chưa đủ đáp án';
    if (cauHoi.options.filter((dapAn) => dapAn.isCorrect).length !== 1) return 'Chưa chọn đáp án đúng';
  }
  return '';
}
export function tongQuan(danhSachCauHoi) {
  const danhSachLoi = danhSachCauHoi.map(kiemTra);
  const n = danhSachLoi.length,
    hoanThanh = danhSachLoi.filter((x) => !x).length;
  $('complete').textContent = `${hoanThanh}/${n} câu hoàn thành`;
  $('progress').value = n ? hoanThanh / n : 0;
  $('minutes').textContent = ($('f-duration').value || '—') + ' phút';
  $('jump').innerHTML = danhSachLoi
    .map(
      (lyDo, i) =>
        `<button type="button" data-index="${i}" draggable="true" class="${lyDo ? 'missing' : 'done'}" title="Câu ${i + 1} · ${lyDo || 'Hoàn thành'}">${i + 1}</button>`,
    )
    .join('');
  danhSachLoi.forEach((loiGapPhai, i) => {
    const goiY = $('q-' + i)?.querySelector('.question-error');
    if (goiY) goiY.textContent = loiGapPhai;
  });
}
export function xemTruoc(danhSachCauHoi) {
  const hopThoai = $('preview');
  hopThoai.querySelector('article').innerHTML =
    `<h2>${GiaoDien.maHoaHtml($('f-title').value || 'Đề chưa đặt tên')}</h2>
 <p>${GiaoDien.maHoaHtml($('f-subject').selectedOptions[0]?.text)} · ${GiaoDien.maHoaHtml($('f-duration').value)} phút · ${GiaoDien.maHoaHtml($('f-total').value)} điểm</p>
 <p class="q-content">${GiaoDien.maHoaHtml($('f-notes').value)}</p>
 ${danhSachCauHoi.map((cauHoi, i) => `<section class="q-item">${cauHoi.doanChung && danhSachCauHoi[i - 1]?.nhom !== cauHoi.nhom ? `<p class="q-content">${GiaoDien.maHoaHtml(cauHoi.doanChung)}</p>` : ''}<b>Câu ${i + 1} (${GiaoDien.maHoaHtml(cauHoi.score)} điểm)</b><p class="q-content">${NoiDung.hien(cauHoi.content)}</p>${cauHoi.options.map((dapAn, j) => `<p>${String.fromCharCode(65 + j)}. ${NoiDung.hien(dapAn.content)}</p>`).join('')}</section>`).join('') || 'Chưa có câu hỏi.'}`;
  hopThoai.showModal();
}
