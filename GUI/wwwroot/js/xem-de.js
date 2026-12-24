// Các hàm dựng HTML để hiển thị một đề thi. Cần nạp giao-dien.js và bang.js trước.
const HienThiDe = {
  thongTin(nhan, giaTri) {
    return `<div class="info-item"><small>${nhan}</small>${giaTri}</div>`;
  },

  taoHtmlCauHoi(cauHoi, i, ds) {
    const tuyChon = cauHoi.options
      .map(
        (dapAn) => `
      <div class="opt ${dapAn.isCorrect ? 'correct' : ''}">
        ${GiaoDien.maHoaHtml(dapAn.label)}. ${NoiDung.hien(dapAn.content)}
        ${dapAn.isCorrect ? '<i class="bi bi-check-circle-fill" style="color: var(--success)"></i>' : ''}
      </div>`,
      )
      .join('');

    return `
      <div class="q-item">
        <div class="q-head">
          ${cauHoi.doanChung && ds?.[i - 1]?.nhom !== cauHoi.nhom ? '<p class="q-content">' + GiaoDien.maHoaHtml(cauHoi.doanChung) + '</p>' : ''}<b>Câu ${cauHoi.orderNo}</b>
          <span class="badge badge-blue">${GiaoDien.maHoaHtml(Nhan.QUESTION_TYPE[cauHoi.questionType] || cauHoi.questionType)}</span>
          <span class="badge badge-gray">${GiaoDien.maHoaHtml(Nhan.DIFFICULTY[cauHoi.difficulty] || cauHoi.difficulty)}</span>
          <span class="badge badge-amber">${cauHoi.score} điểm</span>
        </div>
        <div class="q-content">${NoiDung.hien(cauHoi.content)}</div>
        ${tuyChon}
        ${cauHoi.huongDanCham ? '<div class="cham-tu-luan"><strong>Đáp án và hướng dẫn chấm</strong><div class="q-content">' + GiaoDien.maHoaHtml(cauHoi.huongDanCham) + '</div></div>' : ''}
      </div>`;
  },

  taoHtmlLichSu(danhSach) {
    if (!danhSach.length) return '<div class="text-muted">Chưa có lịch sử</div>';
    return `<ul class="timeline">${danhSach
      .map((h) => {
        const thayDoi =
          h.fromStatus && h.fromStatus !== h.toStatus
            ? `${GiaoDien.nhanTrangThai(h.fromStatus)} <i class="bi bi-arrow-right"></i> ${GiaoDien.nhanTrangThai(h.toStatus)}`
            : GiaoDien.nhanTrangThai(h.toStatus);
        return `
        <li class="tl-item">
          <div class="flex items-center wrap gap-8">${Nhan.taoNhan(Nhan.HISTORY_ACTION, h.action)} ${thayDoi}</div>
          <div class="tl-meta"><i class="bi bi-person"></i> ${GiaoDien.maHoaHtml(h.performerName)} · ${GiaoDien.dinhDangNgayGio(h.createdAt, true)}${h.banPdf ? ' · PDF V' + h.banPdf : h.phienBan ? ' · v' + h.phienBan : ''}</div>
          ${h.comment ? `<div class="tl-comment">${GiaoDien.maHoaHtml(h.comment)}</div>` : ''}
        </li>`;
      })
      .join('')}</ul>`;
  },
};
