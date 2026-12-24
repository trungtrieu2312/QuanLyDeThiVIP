import { TRAC_NGHIEM, quyDoiDiem, dinhDang, toiDaHaiSoLe } from './cau-hoi.js';

const $ = (id) => document.getElementById(id);

// ---------- Kiểm tra dữ liệu trước khi lưu (khớp với quy tắc của server) ----------
function baoLoi(thongBao, maPhanTu) {
  GiaoDien.baoLoi(thongBao);
  const phanTu = $(maPhanTu);
  if (phanTu) {
    phanTu.querySelector('[data-fold][aria-expanded="false"]')?.click();
    if (phanTu.matches('input,select')) GiaoDien.loiTruong(maPhanTu, thongBao);
    phanTu.scrollIntoView({ behavior: 'smooth', block: 'center' });
    const coTheChon = phanTu.matches('input, textarea, select')
      ? phanTu
      : phanTu.querySelector('textarea, input');
    if (coTheChon) coTheChon.focus({ preventScroll: true });
  }
  return null;
}

export function thuThap(danhSachCauHoi) {
  const tieuDe = $('f-title').value.trim();
  if (!tieuDe) return baoLoi('Vui lòng nhập tiêu đề đề thi', 'f-title');

  const maMonHoc = Number($('f-subject').value);
  if (!maMonHoc) return baoLoi('Vui lòng chọn môn học', 'f-subject');

  const thoiLuong = Number($('f-duration').value);
  if (!Number.isInteger(thoiLuong) || thoiLuong < 1 || thoiLuong > 600)
    return baoLoi('Thời gian làm bài phải là số nguyên từ 1 đến 600 phút', 'f-duration');

  const tongDiem = Number($('f-total').value);
  if (!(tongDiem >= 0.01 && tongDiem <= 999) || !toiDaHaiSoLe(tongDiem))
    return baoLoi('Tổng điểm phải từ 0,01 đến 999 và tối đa 2 chữ số thập phân', 'f-total');

  for (let i = 0; i < danhSachCauHoi.length; i++) {
    const cauHoi = danhSachCauHoi[i];
    const soThuTu = i + 1;
    const id = 'q-' + i;

    if (!cauHoi.content.trim()) return baoLoi(`Câu ${soThuTu}: chưa nhập nội dung câu hỏi`, id);

    const diem = Number(cauHoi.score);
    if (cauHoi.score === '' || !Number.isFinite(diem) || diem < 0 || diem > 100 || !toiDaHaiSoLe(diem))
      return baoLoi(`Câu ${soThuTu}: điểm phải từ 0 đến 100 và tối đa 2 chữ số thập phân`, id);

    if (cauHoi.options.length > 4)
      return baoLoi('Câu ' + soThuTu + ' có hơn 4 đáp án. Hãy giữ lại tối đa 4 đáp án và kiểm tra đáp án đúng.', id);
    if (cauHoi.questionType === TRAC_NGHIEM && cauHoi.options.some((dapAn) => !dapAn.content.trim()))
      return baoLoi(`Câu ${soThuTu}: có đáp án chưa nhập nội dung (hãy điền hoặc xóa đáp án đó)`, id);
  }

  const giaTriDot = $('f-period').value;
  return {
    title: tieuDe,
    subjectId: maMonHoc,
    examPeriodId: giaTriDot ? Number(giaTriDot) : null,
    examType: $('f-type').value,
    durationMinutes: thoiLuong,
    totalScore: tongDiem,
    notes: $('f-notes').value.trim() || null,
    questions: danhSachCauHoi.map((cauHoi) => ({
      id: cauHoi.id || 0,
      huongDanCham: cauHoi.questionType === TRAC_NGHIEM ? null : cauHoi.huongDanCham?.trim() || null,
      khoaTron: !!cauHoi.khoaTron,
      content: cauHoi.content.trim(),
      questionType: cauHoi.questionType,
      difficulty: cauHoi.difficulty,
      score: Number(cauHoi.score),
      options:
        cauHoi.questionType === TRAC_NGHIEM
          ? cauHoi.options.map((dapAn) => ({
              id: dapAn.id || 0,
              content: dapAn.content.trim(),
              isCorrect: dapAn.isCorrect,
            }))
          : [],
    })),
  };
}

// Điều kiện RIÊNG để gửi duyệt (lưu nháp thì không cần). Trả về danh sách lỗi.
export function kiemTraGuiDuyet(noiDungGui) {
  const { questions: danhSachCauHoi } = noiDungGui;
  const danhSachLoi = [];
  if (!noiDungGui.examPeriodId)
    danhSachLoi.push('Chưa chọn đợt thi (Khảo thí không in được đề thiếu đợt thi)');
  if (noiDungGui.questions.length === 0) danhSachLoi.push('Đề chưa có câu hỏi nào');

  danhSachCauHoi.forEach((cauHoi, i) => {
    if (cauHoi.questionType !== TRAC_NGHIEM) {
      if (!cauHoi.huongDanCham) danhSachLoi.push(`Câu ${i + 1}: chưa có hướng dẫn chấm tự luận`);
      return;
    }
    if (cauHoi.options.length < 2) danhSachLoi.push(`Câu ${i + 1}: cần ít nhất 2 đáp án`);
    if (cauHoi.options.filter((dapAn) => dapAn.isCorrect).length !== 1)
      danhSachLoi.push(`Câu ${i + 1}: phải chọn đúng 1 đáp án đúng`);
  });

  const tongQuyDoi = danhSachCauHoi.reduce((t, cauHoi) => t + quyDoiDiem(cauHoi.score), 0);
  if (danhSachCauHoi.length && tongQuyDoi !== quyDoiDiem(noiDungGui.totalScore))
    danhSachLoi.push(
      `Tổng điểm các câu (${dinhDang(tongQuyDoi)}) khác tổng điểm của đề (${dinhDang(quyDoiDiem(noiDungGui.totalScore))})`,
    );
  return danhSachLoi;
}
