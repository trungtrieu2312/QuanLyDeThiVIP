const toi = BoCuc.khoiTao({ title: 'Tất cả đề thi', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let SO_DONG = 15;

  let tatCa = []; // kết quả sau khi lọc ở server
  let trang = 1;
  const sapXepDong = dieuKhienBang(
    [
      'code',
      'title',
      (e) => bangBoMon[e.departmentId],
      'creatorName',
      'examPeriodName',
      'questionCount',
      'status',
      'updatedAt'
    ],
    (n) => {
      SO_DONG = n;
      trang = 1;
      hienThi();
    },
    SO_DONG
  );
  let bangBoMon = {}; // id bộ môn -> tên
  let soYeuCau = 0;

  const DANG_TAI = `<tr><td colspan="9"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function taiDanhMuc() {
    const [danhSachBoMon, giaoVien, cacDotThi] = await Promise.all([
      API.get('/api/departments'),
      API.get('/api/users' + taoTruyVan({ role: 'GiaoVien' })),
      API.get('/api/exam-periods')
    ]);
    danhSachBoMon.forEach((d) => {
      bangBoMon[d.id] = d.name;
    });

    $('f-dept').innerHTML =
      '<option value="">Tất cả bộ môn</option>' +
      danhSachBoMon.map((d) => `<option value="${d.id}">${GiaoDien.maHoaHtml(d.name)}</option>`).join('');
    $('f-teacher').innerHTML =
      '<option value="">Tất cả giáo viên</option>' +
      giaoVien.map((t) => `<option value="${t.id}">${GiaoDien.maHoaHtml(t.fullName)}</option>`).join('');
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
        '/api/admin/exams' +
          taoTruyVan({
            keyword: $('kw').value.trim(),
            departmentId: $('f-dept').value,
            createdBy: $('f-teacher').value,
            examPeriodId: $('f-period').value,
            status: $('f-status').value
          })
      );
      if (soThuTu !== soYeuCau) return;
      tatCa = duLieu;
      trang = 1;
      hienThi();
    } catch (loiGapPhai) {
      if (soThuTu !== soYeuCau) return;
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function hienThi() {
    const dangLoc =
      $('kw').value.trim() ||
      $('f-dept').value ||
      $('f-teacher').value ||
      $('f-period').value ||
      $('f-status').value;
    $('summary').textContent = dangLoc ? `Tìm thấy ${tatCa.length} đề thi` : `Tổng cộng ${tatCa.length} đề thi`;

    if (tatCa.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-files"></i>Không có đề thi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const phanTrang = sapXepDong(tatCa).slice((trang - 1) * SO_DONG, trang * SO_DONG);
    $('rows').innerHTML = phanTrang
      .map(
        (e) => `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(e.code)}</b></td>
        <td>
          <div>${GiaoDien.maHoaHtml(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(e.subjectCode)} · ${GiaoDien.maHoaHtml(e.subjectName)}</div>
        </td>
        <td>${GiaoDien.maHoaHtml(bangBoMon[e.departmentId] || '—')}</td>
        <td>${GiaoDien.maHoaHtml(e.creatorName)}</td>
        <td>${e.examPeriodName ? GiaoDien.maHoaHtml(e.examPeriodName) : '<span class="text-muted">—</span>'}</td>
        <td>${e.questionCount}</td>
        <td>${GiaoDien.nhanTrangThai(e.status)}</td>
        <td>${GiaoDien.dinhDangNgayGio(e.updatedAt)}</td>
        <td class="actions"><button class="btn-icon" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button></td>
      </tr>`
      )
      .join('');

    PhanTrang.hienThi($('pager'), { page: trang, pageSize: SO_DONG, total: tatCa.length }, (p) => {
      trang = p;
      hienThi();
    });
  }

  // ---------- Chi tiết đề ----------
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
        ${GiaoDien.maHoaHtml(o.label)}. ${GiaoDien.maHoaHtml(o.content)}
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
        <div class="q-content">${GiaoDien.maHoaHtml(q.content)}</div>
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
          <div class="tl-meta"><i class="bi bi-person"></i> ${GiaoDien.maHoaHtml(h.performerName)} · ${GiaoDien.dinhDangNgayGio(h.createdAt)}</div>
          ${h.comment ? `<div class="tl-comment">${GiaoDien.maHoaHtml(h.comment)}</div>` : ''}
        </li>`;
      })
      .join('')}</ul>`;
  }

  async function moChiTiet(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    moHopThoai('detail-modal');

    try {
      const [deThi, lichSu] = await Promise.all([
        API.get(`/api/admin/exams/${id}`),
        API.get(`/api/admin/exams/${id}/history`)
      ]);

      const tong = deThi.questions.reduce((t, q) => t + Number(q.score), 0);
      const canhBaoTong =
        Math.abs(tong - Number(deThi.totalScore)) > 0.001
          ? ` <span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Không khớp</span>`
          : '';

      $('dt-title').textContent = `${deThi.code} - ${deThi.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${thongTin('Trạng thái', GiaoDien.nhanTrangThai(deThi.status))}
          ${thongTin('Môn học', GiaoDien.maHoaHtml(deThi.subjectCode + ' · ' + deThi.subjectName))}
          ${thongTin('Bộ môn', GiaoDien.maHoaHtml(bangBoMon[deThi.departmentId] || '—'))}
          ${thongTin('Đợt thi', deThi.examPeriodName ? GiaoDien.maHoaHtml(deThi.examPeriodName) : '—')}
          ${thongTin('Giáo viên soạn', GiaoDien.maHoaHtml(deThi.creatorName))}
          ${thongTin('Loại đề', GiaoDien.maHoaHtml(Nhan.EXAM_TYPE[deThi.examType] || deThi.examType))}
          ${thongTin('Thời gian làm bài', deThi.durationMinutes + ' phút')}
          ${thongTin('Tổng điểm', deThi.totalScore)}
          ${thongTin('Tổng điểm các câu', tong + canhBaoTong)}
          ${thongTin('Tạo lúc', GiaoDien.dinhDangNgayGio(deThi.createdAt))}
          ${thongTin('Gửi duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.submittedAt))}
          ${thongTin('Duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.approvedAt))}
        </div>
        ${deThi.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${GiaoDien.maHoaHtml(deThi.notes)}</div></div>` : ''}

        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${deThi.questions.length})</div>
        ${deThi.questions.length ? deThi.questions.map(taoHtmlCauHoi).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${taoHtmlLichSu(lichSu)}`;
    } catch (loiGapPhai) {
      dongHopThoai('detail-modal');
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-id]');
    if (nut) moChiTiet(Number(nut.dataset.id));
  });

  // ---------- Lọc ----------
  $('kw').addEventListener('input', GiaoDien.triHoan(taiDuLieu, 300));
  ['f-dept', 'f-teacher', 'f-period', 'f-status'].forEach((id) => $(id).addEventListener('change', taiDuLieu));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-dept', 'f-teacher', 'f-period', 'f-status'].forEach((id) => {
      $(id).value = '';
    });
    taiDuLieu();
  });

  // ---------- Chạy lần đầu ----------
  taiDanhMuc()
    .then(() => {
      taiDuLieu();
      // Cho phép mở thẳng một đề: /admin/exams.html?open=3
      const mo = Number(new URLSearchParams(location.search).get('open'));
      if (mo) moChiTiet(mo);
    })
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
    });
}
