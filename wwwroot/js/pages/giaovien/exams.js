import { xemPdf } from '../../tai-lieu.js';
const thungRac = new URLSearchParams(location.search).get('trash') === '1';
const toi = BoCuc.khoiTao({ title: thungRac ? 'Thùng rác' : 'Đề thi của tôi', roles: ['GiaoVien'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  if (thungRac) {
    document.title = 'Thùng rác · Đề thi của tôi';
    $('exam-heading').textContent = 'Thùng rác';
    $('trash-link').href = location.pathname;
    $('trash-link').innerHTML = '<i class="bi bi-arrow-left"></i> Đề thi của tôi';
    $('date-heading').textContent = 'Ngày xóa';
    $('f-status').classList.add('hidden');
  }
  let SO_DONG = 10;
  const duocSua = (trangThai) => trangThai === 'Draft' || trangThai === 'NeedsRevision';

  let tatCa = [];
  let trang = 1;
  const sapXepDong = dieuKhienBang(
    ['code', 'title', 'examPeriodName', 'questionCount', 'status', 'updatedAt'],
    (n) => {
      SO_DONG = n;
      trang = 1;
      hienThi();
    },
    SO_DONG
  );
  let soYeuCau = 0;
  let boNhoNhanXet = {}; // id đề -> nhận xét gần nhất khi bị trả về

  const DANG_TAI = `<tr><td colspan="7"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // Gửi đề từ trang đăng sang (exam-edit.html) báo về bằng ?sent=1
  if (!thungRac && new URLSearchParams(location.search).get('sent')) {
    GiaoDien.thanhCong('Đã gửi đề cho Trưởng bộ môn duyệt');
    history.replaceState(null, '', location.pathname);
  }

  // ---------- Nạp các ô chọn ----------
  async function taiDanhMuc() {
    const [cacMonHoc, cacDotThi] = await Promise.all([
      API.get('/api/subjects' + taoTruyVan({ departmentId: toi.departmentId })),
      API.get('/api/exam-periods')
    ]);
    $('f-subject').innerHTML =
      '<option value="">Tất cả môn học</option>' +
      cacMonHoc
        .map(
          (s) => `<option value="${s.id}">${GiaoDien.maHoaHtml(s.code)} - ${GiaoDien.maHoaHtml(s.name)}</option>`
        )
        .join('');
    $('f-period').innerHTML =
      '<option value="">Tất cả đợt thi</option>' +
      cacDotThi.map((p) => `<option value="${p.id}">${GiaoDien.maHoaHtml(p.name)}</option>`).join('');
    $('f-status').innerHTML =
      '<option value="">Tất cả trạng thái</option>' +
      Object.entries(GiaoDien.STATUS)
        .map(([k, v]) => `<option value="${k}">${GiaoDien.maHoaHtml(v.text)}</option>`)
        .join('');
  }

  // ---------- Nạp danh sách đề ----------
  async function taiDuLieu() {
    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/exams' +
          taoTruyVan({
            keyword: $('kw').value.trim(),
            subjectId: $('f-subject').value,
            examPeriodId: $('f-period').value,
            thungRac: thungRac || undefined,
            status: thungRac ? undefined : $('f-status').value
          })
      );
      if (soThuTu !== soYeuCau) return;
      tatCa = duLieu;
      boNhoNhanXet = {};
      trang = 1;
      hienThi();
    } catch (loiGapPhai) {
      if (soThuTu !== soYeuCau) return;
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function hienThi() {
    const dangLoc = $('kw').value.trim() || $('f-subject').value || $('f-period').value || $('f-status').value;
    $('summary').textContent = thungRac
      ? `${tatCa.length} đề nháp${dangLoc ? ' phù hợp' : ''}. Khôi phục để tiếp tục soạn đề.`
      : dangLoc ? `Tìm thấy ${tatCa.length} đề thi` : `Bạn có ${tatCa.length} đề thi`;

    if (tatCa.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-file-earmark-text"></i>${dangLoc ? 'Không có đề thi phù hợp' : thungRac ? 'Thùng rác trống' : 'Bạn chưa soạn đề nào. Bấm "Soạn đề mới" để bắt đầu.'}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const phanTrang = sapXepDong(tatCa).slice((trang - 1) * SO_DONG, trang * SO_DONG);
    $('rows').innerHTML = phanTrang.map(taoHtmlDong).join('');
    PhanTrang.hienThi($('pager'), { page: trang, pageSize: SO_DONG, total: tatCa.length }, (p) => {
      trang = p;
      hienThi();
    });
    taiNhanXet(phanTrang);
  }

  function taoHtmlDong(e) {
    const coTheSua = duocSua(e.status);
    const khongCoDot = e.examPeriodName
      ? GiaoDien.maHoaHtml(e.examPeriodName)
      : '<span class="text-muted">Chưa chọn</span>';
    const thaoTac = thungRac
      ? `<button class="btn btn-secondary" data-act="restore" data-id="${e.id}"><i class="bi bi-arrow-counterclockwise"></i> Khôi phục</button>`
      : `
          <button class="btn-icon" data-act="view" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button>
          ${coTheSua ? `<a class="btn-icon" style="display: inline-block" href="/giaovien/${e.banPdf ? 'tai-pdf' : 'exam-edit'}.html?id=${e.id}" title="Sửa đề"><i class="bi bi-pencil-square"></i></a>` : ''}
          ${coTheSua ? `<button class="btn-icon" data-act="send" data-id="${e.id}" title="Gửi duyệt"><i class="bi bi-send"></i></button>` : ''}
          ${e.status === 'Draft' ? `<button class="btn-icon" style="color: var(--danger)" data-act="trash" data-id="${e.id}" title="Xóa đề nháp" aria-label="Xóa đề nháp ${GiaoDien.maHoaHtml(e.code)}"><i class="bi bi-trash"></i></button>` : ''}`;
    return `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(e.code)}</b></td>
        <td>
          <div>${GiaoDien.maHoaHtml(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(e.subjectCode)} · ${GiaoDien.maHoaHtml(e.subjectName)}</div>
          ${e.status === 'NeedsRevision' ? `<div id="cm-${e.id}" style="font-size: 13px; color: var(--danger)"></div>` : ''}
        </td>
        <td>${khongCoDot}</td>
        <td>${e.banPdf ? 'PDF V' + e.banPdf : e.questionCount}</td>
        <td>${GiaoDien.nhanTrangThai(e.status)}</td>
        <td>${GiaoDien.dinhDangNgayGio(e.updatedAt)}</td>
        <td class="actions">${thaoTac}</td>
      </tr>`;
  }

  // Đề bị trả về: hiện nhận xét của Trưởng bộ môn ngay dưới tiêu đề
  function taiNhanXet(danhSach) {
    danhSach
      .filter((e) => e.status === 'NeedsRevision')
      .forEach(async (e) => {
        if (!(e.id in boNhoNhanXet)) {
          try {
            const lichSu = await API.get(`/api/exams/${e.id}/history`);
            const biTuChoi = [...lichSu].reverse().find((h) => h.action === 'Reject');
            boNhoNhanXet[e.id] = biTuChoi ? biTuChoi.comment : null;
          } catch {
            boNhoNhanXet[e.id] = null;
          }
        }
        const phanTu = $('cm-' + e.id);
        const vanBan = boNhoNhanXet[e.id];
        if (phanTu && vanBan) {
          const ngan = vanBan.length > 120 ? vanBan.slice(0, 120) + '…' : vanBan;
          phanTu.innerHTML = `<i class="bi bi-chat-left-text"></i> Nhận xét: ${GiaoDien.maHoaHtml(ngan)}`;
        }
      });
  }

  // ---------- Gửi duyệt ----------
  async function guiDe(deThi) {
    if (deThi.banPdf && deThi.status === 'NeedsRevision') {
      GiaoDien.baoLoi('Hãy chọn Sửa đề để tải lên bản PDF đã chỉnh sửa.');
      return false;
    }
    if (!deThi.examPeriodId) {
      GiaoDien.baoLoi(
        'Đề chưa chọn đợt thi. Hãy sửa đề và chọn đợt thi trước khi gửi duyệt (Khảo thí không in được đề thiếu đợt thi).'
      );
      return false;
    }
    const thanhCong = await GiaoDien.xacNhan({
      title: 'Gửi duyệt',
      message: `Gửi đề ${deThi.code} cho Trưởng bộ môn duyệt? Trong lúc chờ duyệt bạn không sửa được đề.`,
      confirmText: 'Gửi duyệt'
    });
    if (!thanhCong) return false;

    try {
      await API.post(`/api/exams/${deThi.id}/submit?phienBan=${deThi.phienBan}`);
      GiaoDien.thanhCong('Đã gửi đề cho Trưởng bộ môn duyệt');
      return true;
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message); // gồm cả danh sách lỗi cụ thể nếu đề chưa đủ điều kiện
      return false;
    }
  }

  // ---------- Hộp thoại chi tiết ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  $('detail-modal').addEventListener('click', (e) => {
    if (e.target.id === 'detail-modal') dongHopThoai('detail-modal');
  });
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') dongHopThoai('detail-modal');
  });

  const thongTin = (nhan, giaTri) => `<div class="info-item"><small>${nhan}</small>${giaTri}</div>`;

  function taoHtmlCauHoi(q) {
    const tuyChon = q.options
      .map(
        (o) => `
      <div class="opt ${o.isCorrect ? 'correct' : ''}">
        ${GiaoDien.maHoaHtml(o.label)}. ${NoiDung.hien(o.content)}
        ${o.isCorrect ? '<i class="bi bi-check-circle-fill" style="color: var(--success)"></i>' : ''}
      </div>`
      )
      .join('');
    return `
      <div class="q-item">
        <div class="q-head">
          <b>Câu ${q.orderNo}</b>
          <span class="badge badge-blue">${GiaoDien.maHoaHtml(Nhan.QUESTION_TYPE[q.questionType] || q.questionType)}</span>
          <span class="badge badge-gray">${GiaoDien.maHoaHtml(Nhan.DIFFICULTY[q.difficulty] || q.difficulty)}</span>
          <span class="badge badge-amber">${q.score} điểm</span>
        </div>
        <div class="q-content">${NoiDung.hien(q.content)}</div>
        ${tuyChon}
      </div>`;
  }

  function taoHtmlLichSu(danhSach) {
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
  }

  async function moChiTiet(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    $('dt-actions').innerHTML = '';
    moHopThoai('detail-modal');

    try {
      const [deThi, lichSu] = await Promise.all([
        API.get(`/api/exams/${id}`),
        API.get(`/api/exams/${id}/history`)
      ]);

      // Đề đang bị trả về: đưa nhận xét lên đầu
      let lanSua = '';
      if (deThi.status === 'NeedsRevision') {
        const biTuChoi = [...lichSu].reverse().find((h) => h.action === 'Reject');
        if (biTuChoi) {
          lanSua = `
            <div class="alert alert-warning">
              <i class="bi bi-chat-left-text-fill"></i>
              <div>
                <b>Trưởng bộ môn yêu cầu chỉnh sửa</b> (${GiaoDien.maHoaHtml(biTuChoi.performerName)}, ${GiaoDien.dinhDangNgayGio(biTuChoi.createdAt)})
                <div class="msg mt-8">${GiaoDien.maHoaHtml(biTuChoi.comment || '(không có nhận xét)')}</div>
              </div>
            </div>`;
        }
      }

      const tong = deThi.questions.reduce((t, q) => t + Number(q.score), 0);
      $('dt-title').textContent = `${deThi.code} - ${deThi.title}`;
      $('dt-body').innerHTML = `
        ${lanSua}
        <div class="info-grid">
          ${thongTin('Trạng thái', GiaoDien.nhanTrangThai(deThi.status))}
          ${thongTin('Môn học', GiaoDien.maHoaHtml(deThi.subjectCode + ' · ' + deThi.subjectName))}
          ${thongTin('Đợt thi', deThi.examPeriodName ? GiaoDien.maHoaHtml(deThi.examPeriodName) : '—')}
          ${thongTin('Loại đề', GiaoDien.maHoaHtml(Nhan.EXAM_TYPE[deThi.examType] || deThi.examType))}
          ${thongTin('Thời gian làm bài', deThi.durationMinutes + ' phút')}
          ${thongTin('Tổng điểm', deThi.totalScore)}
          ${deThi.banPdf ? thongTin('Bản PDF', 'V' + deThi.banPdf) : thongTin('Tổng điểm các câu', tong)}
          ${thongTin('Gửi duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.submittedAt))}
          ${thongTin('Duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.approvedAt))}
        </div>
        ${deThi.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${GiaoDien.maHoaHtml(deThi.notes)}</div></div>` : ''}

        ${
          deThi.banPdf
            ? '<div id="tai-lieu"></div>'
            : `
        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${deThi.questions.length})</div>
        ${deThi.questions.length ? deThi.questions.map(taoHtmlCauHoi).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

`
        }
        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${taoHtmlLichSu(lichSu)}`;

      if (deThi.banPdf) xemPdf($('tai-lieu'), deThi);
      if (duocSua(deThi.status)) {
        $('dt-actions').innerHTML = `
          <a class="btn btn-secondary" href="/giaovien/${deThi.banPdf ? 'tai-pdf' : 'exam-edit'}.html?id=${deThi.id}"><i class="bi bi-pencil-square"></i> Sửa đề</a>
          <button class="btn" id="dt-send"><i class="bi bi-send"></i> Gửi duyệt</button>`;
        $('dt-send').addEventListener('click', async () => {
          if (await guiDe(deThi)) {
            dongHopThoai('detail-modal');
            taiDuLieu();
          }
        });
      }
    } catch (loiGapPhai) {
      dongHopThoai('detail-modal');
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  async function chuyenDeNhap(deThi) {
    const ten = `${deThi.code} – ${deThi.title}`;
    const dongY = await GiaoDien.xacNhan({
      title: thungRac ? 'Khôi phục đề nháp?' : 'Xóa đề nháp?',
      message: thungRac
        ? `Đưa “${ten}” trở lại danh sách Đề thi của tôi?`
        : `Chuyển “${ten}” vào Thùng rác? Bạn có thể khôi phục đề sau. Các câu hỏi trong ngân hàng vẫn được giữ nguyên.`,
      confirmText: thungRac ? 'Khôi phục' : 'Chuyển vào Thùng rác',
      danger: !thungRac,
      focusCancel: !thungRac
    });
    if (!dongY) return;

    const url = `/api/exams/${deThi.id}${thungRac ? '/restore' : ''}?phienBan=${deThi.phienBan}`;
    try {
      if (thungRac) await API.post(url);
      else await API.delete(url);
      GiaoDien.thanhCong(thungRac ? 'Đã khôi phục đề nháp' : 'Đã chuyển đề nháp vào Thùng rác');
    } catch (loi) {
      GiaoDien.baoLoi(loi.message);
    }
    await taiDuLieu();
  }

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', async (e) => {
    const nut = e.target.closest('button[data-act]');
    if (!nut) return;
    const id = Number(nut.dataset.id);

    if (nut.dataset.act === 'trash' || nut.dataset.act === 'restore') {
      const deThi = tatCa.find((x) => x.id === id && x.status === 'Draft');
      if (deThi) await chuyenDeNhap(deThi);
    } else if (nut.dataset.act === 'view') moChiTiet(id);
    else if (nut.dataset.act === 'send') {
      const deThi = tatCa.find((x) => x.id === id);
      if (deThi && (await guiDe(deThi))) taiDuLieu();
    }
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', GiaoDien.triHoan(taiDuLieu, 300));
  ['f-subject', 'f-period', 'f-status'].forEach((id) => $(id).addEventListener('change', taiDuLieu));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-subject', 'f-period', 'f-status'].forEach((id) => {
      $(id).value = '';
    });
    taiDuLieu();
  });

  taiDanhMuc()
    .then(async () => {
      const truyVan = new URLSearchParams(location.search);
      if (!thungRac && [...$('f-status').options].some((o) => o.value === truyVan.get('status')))
        $('f-status').value = truyVan.get('status');
      await taiDuLieu();
      if (!thungRac && Number(truyVan.get('open'))) moChiTiet(Number(truyVan.get('open')));
    })
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
    });
}
