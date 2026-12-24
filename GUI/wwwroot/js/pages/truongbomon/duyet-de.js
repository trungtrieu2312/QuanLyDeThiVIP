import { xemPdf } from '../../tai-lieu.js';
const toi = BoCuc.khoiTao({ title: 'Duyệt đề thi', roles: ['TruongBoMon'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let SO_DONG = 10;

  let tatCa = [];
  let trang = 1;
  const sapXepDong = dieuKhienBang(
    ['code', 'title', 'creatorName', 'examPeriodName', 'questionCount', 'status', 'submittedAt'],
    (n) => {
      SO_DONG = n;
      trang = 1;
      hienThi();
    },
    SO_DONG
  );
  let soYeuCau = 0;
  let laTruongBoMon = false; // có phải Trưởng bộ môn được gán cho bộ môn không
  let deHienTai = null; // đề đang mở trong hộp thoại
  let canhBaoHienTai = []; // cảnh báo nội dung của đề đang mở
  let quyetDinh = null; // 'approve' | 'reject'

  const CAC_COT = 8;
  const DANG_TAI = `<tr><td colspan="${CAC_COT}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const dongLoi = (loiNhan) =>
    `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  // ---------- Danh sách đề ----------
  async function taiDuLieu() {
    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/reviews' +
          taoTruyVan({
            keyword: $('kw').value.trim(),
            subjectId: $('f-subject').value,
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
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function hienThi() {
    const trangThai = $('f-status').value;
    const dangLoc = $('kw').value.trim() || $('f-subject').value || $('f-period').value;

    // Đang xem đề chờ duyệt: đề gửi sớm nhất đứng đầu để duyệt theo thứ tự
    const danhSach =
      trangThai === 'Pending'
        ? [...tatCa].sort((a, b) => (a.submittedAt || '').localeCompare(b.submittedAt || ''))
        : tatCa;

    if (trangThai === 'Pending' && !dangLoc) {
      $('summary').textContent = danhSach.length
        ? `Có ${danhSach.length} đề đang chờ bạn duyệt`
        : 'Không có đề nào đang chờ duyệt';
    } else {
      $('summary').textContent =
        dangLoc || trangThai ? `Tìm thấy ${danhSach.length} đề thi` : `Bộ môn có ${danhSach.length} đề thi đã gửi`;
    }

    if (danhSach.length === 0) {
      const loiNhan =
        trangThai === 'Pending' && !dangLoc ? 'Hiện không có đề nào chờ duyệt' : 'Không có đề thi phù hợp';
      $('rows').innerHTML =
        `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-${trangThai === 'Pending' ? 'check2-circle' : 'files'}"></i>${loiNhan}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const phanTrang = sapXepDong(danhSach).slice((trang - 1) * SO_DONG, trang * SO_DONG);
    $('rows').innerHTML = phanTrang
      .map(
        (e) => `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(e.code)}</b></td>
        <td>
          <div>${GiaoDien.maHoaHtml(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(e.subjectCode)} · ${GiaoDien.maHoaHtml(e.subjectName)}</div>
        </td>
        <td>${GiaoDien.maHoaHtml(e.creatorName)}</td>
        <td>${e.examPeriodName ? GiaoDien.maHoaHtml(e.examPeriodName) : '<span class="text-muted">—</span>'}</td>
        <td>${e.banPdf ? 'PDF V' + e.banPdf : e.questionCount}</td>
        <td>${GiaoDien.nhanTrangThai(e.status)}</td>
        <td>${GiaoDien.dinhDangNgayGio(e.submittedAt)}</td>
        <td class="actions">
          ${
            e.status === 'Pending'
              ? `<button class="btn btn-sm" data-id="${e.id}"><i class="bi bi-clipboard-check"></i> Xem xét</button>`
              : `<button class="btn-icon" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button>`
          }
        </td>
      </tr>`
      )
      .join('');

    PhanTrang.hienThi($('pager'), { page: trang, pageSize: SO_DONG, total: danhSach.length }, (p) => {
      trang = p;
      hienThi();
    });
  }

  // ---------- Hộp thoại ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  $('detail-modal').addEventListener('click', (e) => {
    if (e.target.id === 'detail-modal') dongHopThoai('detail-modal');
  });
  document.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape') return;
    // Đang mở hộp nhận xét thì chỉ đóng hộp đó, giữ lại hộp chi tiết bên dưới
    if (!$('decision-modal').classList.contains('hidden')) dongHopThoai('decision-modal');
    else dongHopThoai('detail-modal');
  });

  // ---------- Xem và đánh giá đề ----------
  async function moChiTiet(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    $('dt-actions').innerHTML = '';
    deHienTai = null;
    moHopThoai('detail-modal');

    try {
      const [phanHoi, lichSu] = await Promise.all([
        API.get(`/api/reviews/${id}`),
        API.get(`/api/reviews/${id}/history`)
      ]);
      const deThi = phanHoi.exam;
      const cacMa = deThi.banPdf ? [] : await API.get('/api/ma-de/'+deThi.id);
      const s = phanHoi.summary;
      deHienTai = deThi;
      $('detail-modal').classList.toggle('duyet-pdf', !!deThi.banPdf);
      canhBaoHienTai = s.contentWarnings || [];

      const diemHopLe = Math.abs(s.sumOfQuestionScores - s.examTotalScore) < 0.001;
      const nhanLoai =
        Object.entries(s.byType)
          .map(
            ([k, c]) =>
              `<span class="badge badge-blue">${GiaoDien.maHoaHtml(Nhan.QUESTION_TYPE[k] || k)}: ${c}</span>`
          )
          .join(' ') || '—';
      const nhanDoKho =
        Object.entries(s.byDifficulty)
          .map(
            ([k, c]) =>
              `<span class="badge badge-gray">${GiaoDien.maHoaHtml(Nhan.DIFFICULTY[k] || k)}: ${c}</span>`
          )
          .join(' ') || '—';

      const cacCanhBao = canhBaoHienTai.length
        ? `<div class="alert alert-warning"><i class="bi bi-exclamation-triangle-fill"></i>
             <div><b>Hệ thống phát hiện vấn đề về nội dung đề:</b><div class="msg">• ${canhBaoHienTai.map(GiaoDien.maHoaHtml).join('\n• ')}</div></div></div>`
        : '';

      $('dt-title').textContent = `${deThi.code} - ${deThi.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${HienThiDe.thongTin('Trạng thái', GiaoDien.nhanTrangThai(deThi.status))}
          ${HienThiDe.thongTin('Môn học', GiaoDien.maHoaHtml(deThi.subjectCode + ' · ' + deThi.subjectName))}
          ${HienThiDe.thongTin('Giáo viên soạn', GiaoDien.maHoaHtml(deThi.creatorName))}
          ${HienThiDe.thongTin('Đợt thi', deThi.examPeriodName ? GiaoDien.maHoaHtml(deThi.examPeriodName) : '—')}
          ${HienThiDe.thongTin('Loại đề', GiaoDien.maHoaHtml(Nhan.EXAM_TYPE[deThi.examType] || deThi.examType))}
          ${HienThiDe.thongTin('Thời gian làm bài', deThi.durationMinutes + ' phút')}
          ${HienThiDe.thongTin('Gửi duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.submittedAt))}
          ${HienThiDe.thongTin('Duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.approvedAt))}
        </div>
        ${deThi.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${GiaoDien.maHoaHtml(deThi.notes)}</div></div>` : ''}

        ${
          deThi.banPdf
            ? `<div class="info-grid">
          ${HienThiDe.thongTin('Khoa', GiaoDien.maHoaHtml(deThi.tenKhoa))}
          ${HienThiDe.thongTin('Bộ môn', GiaoDien.maHoaHtml(deThi.tenBoMon))}
          ${HienThiDe.thongTin('Năm học', GiaoDien.maHoaHtml(deThi.namHoc) + ' · HK' + deThi.hocKy)}
          ${HienThiDe.thongTin('Tài liệu', 'V' + deThi.banPdf + ' · ' + deThi.totalScore + ' điểm')}
        </div>`
            : `
        <div class="section-title"><i class="bi bi-bar-chart-line"></i> Thống kê để đánh giá</div>
        <div class="info-grid">
          ${HienThiDe.thongTin('Số câu hỏi', s.questionCount)}
          ${HienThiDe.thongTin(
            'Tổng điểm các câu / điểm của đề',
            `${s.sumOfQuestionScores} / ${s.examTotalScore} ` +
              (diemHopLe
                ? '<span class="badge badge-green"><i class="bi bi-check"></i>Khớp</span>'
                : '<span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Không khớp</span>')
          )}
          ${HienThiDe.thongTin('Theo loại câu', nhanLoai)}
          ${HienThiDe.thongTin('Theo độ khó', nhanDoKho)}
        </div>
        ${cacCanhBao}

        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${deThi.questions.length})</div>
        ${deThi.questions.length ? deThi.questions.map(HienThiDe.taoHtmlCauHoi).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

`
        }
        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${HienThiDe.taoHtmlLichSu(lichSu)}`;

      if (deThi.banPdf) {
        const thongTin = document.createElement('aside');
        thongTin.append(...$('dt-body').childNodes);
        $('dt-body').append(thongTin);
        xemPdf($('dt-body'), deThi);
      }
      if (cacMa.length) {
        const hop = document.createElement('details');
        hop.innerHTML = '<summary>Kiểm tra bộ mã đề ('+cacMa.length+')</summary><select class="form-control"><option value="">Chọn mã</option>'+cacMa.map(x=>'<option>'+x.ma+'</option>').join('')+'</select><div></div>';
        hop.querySelector('select').onchange = async e => {
          const ma = e.target.value;
          hop.lastChild.replaceChildren();
          if (!ma) return;
          try {
            const ban = await API.get('/api/ma-de/'+deThi.id+'?ma='+ma);
            if(e.target.value===ma) hop.lastChild.innerHTML=ban.questions.map(HienThiDe.taoHtmlCauHoi).join('');
          } catch(err){GiaoDien.baoLoi(err.message)}
        };
        $('dt-body').prepend(hop);
      }
      const danhSach = [...$('dt-body').querySelectorAll('.q-item')];
      if (danhSach.length) {
        const thanhBen = document.createElement('div');
        thanhBen.className = 'review-rail';
        thanhBen.innerHTML =
          '<strong>Đến câu</strong><select aria-label="Đến câu hỏi">' +
          danhSach.map((_, i) => `<option value="${i}">${i + 1} / ${danhSach.length}</option>`).join('') +
          '</select><button class="btn btn-secondary btn-sm">Xem</button><button class="btn btn-secondary btn-sm">Ẩn đáp án</button>';
        const [diDen, batTat] = thanhBen.querySelectorAll('button');
        const oChon = thanhBen.querySelector('select');
        diDen.onclick = oChon.onchange = () => danhSach[Number(oChon.value)].scrollIntoView({ block: 'start' });
        batTat.onclick = () => {
          const an = $('dt-body').classList.toggle('hide-key');
          batTat.textContent = an ? 'Hiện đáp án' : 'Ẩn đáp án';
        };
        $('dt-body').classList.remove('hide-key');
        $('dt-body').prepend(thanhBen);
        $('dt-body').scrollTop = 0;
      }
      // Nút duyệt chỉ có khi đề đang chờ duyệt và bạn là Trưởng bộ môn được gán
      if (deThi.status === 'Pending') {
        if (laTruongBoMon) {
          $('dt-actions').innerHTML = `
            <button type="button" class="btn btn-danger" id="btn-reject"><i class="bi bi-arrow-return-left"></i> Yêu cầu chỉnh sửa</button>
            <button type="button" class="btn btn-success" id="btn-approve"><i class="bi bi-check-lg"></i> Duyệt đề</button>`;
          $('btn-reject').addEventListener('click', () => moXetDuyet('reject'));
          $('btn-approve').addEventListener('click', () => moXetDuyet('approve'));
        } else {
          $('dt-actions').innerHTML =
            `<span class="text-muted"><i class="bi bi-info-circle"></i> Bạn chưa được gán làm Trưởng bộ môn nên chưa duyệt được</span>`;
        }
      }
    } catch (loiGapPhai) {
      dongHopThoai('detail-modal');
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  // ---------- Duyệt hoặc trả về ----------
  function moXetDuyet(kieu) {
    if (deHienTai.banPdf && Number($('dt-body').querySelector('.xem-pdf select')?.value) !== deHienTai.banPdf)
      return GiaoDien.baoLoi('Hãy chọn lại đúng bản PDF mới nhất trước khi xử lý.');
    if (
      deHienTai.banPdf &&
      kieu === 'approve' &&
      !$('dt-body').querySelector('.xem-pdf iframe[src]:not([hidden])')
    )
      return GiaoDien.baoLoi('Hãy tải và kiểm tra PDF trước khi duyệt.');
    quyetDinh = kieu;
    const duyet = kieu === 'approve';

    $('dc-icon').className = 'bi bi-' + (duyet ? 'check-circle-fill' : 'arrow-return-left');
    $('dc-icon').style.color = duyet ? 'var(--success)' : 'var(--danger)';
    $('dc-title').textContent = duyet ? 'Duyệt đề thi' : 'Yêu cầu chỉnh sửa';
    $('dc-desc').textContent = duyet
      ? `Duyệt đề ${deHienTai.code}? Sau khi duyệt, giáo viên không sửa được đề nữa và đề chuyển sang phòng Khảo thí.`
      : `Trả đề ${deHienTai.code} về cho ${deHienTai.creatorName} chỉnh sửa. Giáo viên sẽ đọc nhận xét của bạn rồi sửa và gửi lại.`;
    $('dc-label').textContent = duyet ? 'Nhận xét (không bắt buộc)' : 'Nhận xét cho giáo viên (bắt buộc)';
    $('dc-hint').textContent = duyet
      ? ''
      : 'Nêu rõ cần sửa gì ở câu nào để giáo viên chỉnh đúng. Nhận xét được lưu vào lịch sử.';
    $('dc-comment').value = '';

    const canhBao = duyet && canhBaoHienTai.length > 0;
    $('dc-warn').classList.toggle('hidden', !canhBao);
    if (canhBao) $('dc-warn-text').textContent = 'Đề còn vấn đề về nội dung:\n• ' + canhBaoHienTai.join('\n• ');

    $('dc-submit').className = 'btn ' + (duyet ? 'btn-success' : 'btn-danger');
    $('dc-submit').innerHTML = duyet
      ? '<i class="bi bi-check-lg"></i> Duyệt đề'
      : '<i class="bi bi-arrow-return-left"></i> Trả về';

    moHopThoai('decision-modal');
    $('dc-comment').focus();
  }

  $('decision-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const nhanXet = $('dc-comment').value.trim();
    if (quyetDinh === 'reject' && !nhanXet)
      return GiaoDien.loiTruong('dc-comment', 'Vui lòng nhập nhận xét khi yêu cầu chỉnh sửa');

    const nut = $('dc-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang xử lý...');
    try {
      await API.post(`/api/reviews/${deHienTai.id}/${quyetDinh}`, {
        comment: nhanXet || null,
        phienBan: deHienTai.phienBan
      });
      GiaoDien.thanhCong(quyetDinh === 'approve' ? 'Đã duyệt đề thi' : 'Đã trả đề về cho giáo viên chỉnh sửa');
      dongHopThoai('decision-modal');
      dongHopThoai('detail-modal');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
      if (loiGapPhai.status === 409) {
        // đề vừa bị người khác xử lý: làm mới lại
        dongHopThoai('decision-modal');
        dongHopThoai('detail-modal');
        taiDuLieu();
      }
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-id]');
    if (nut) moChiTiet(Number(nut.dataset.id));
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

  // ---------- Chạy lần đầu ----------
  async function khoiTao() {
    try {
      const hoSo = await API.get('/api/auth/me');
      if (!hoSo.departmentId) {
        $('rows').innerHTML = dongLoi('Tài khoản của bạn chưa thuộc bộ môn nào, hãy liên hệ quản trị viên');
        $('summary').textContent = '';
        return;
      }

      const [boMon, cacMonHoc, cacDotThi] = await Promise.all([
        API.get('/api/departments/' + hoSo.departmentId),
        API.get('/api/subjects' + taoTruyVan({ departmentId: hoSo.departmentId })),
        API.get('/api/exam-periods')
      ]);

      laTruongBoMon = boMon.headUserId === toi.id;
      if (!laTruongBoMon) {
        $('head-warning').innerHTML = `
          <div class="alert alert-warning">
            <i class="bi bi-exclamation-triangle-fill"></i>
            <div>Bạn chưa được gán làm Trưởng bộ môn của <b>${GiaoDien.maHoaHtml(boMon.name)}</b> nên chưa thể xem và duyệt đề. Hãy liên hệ quản trị viên để được gán.</div>
          </div>`;
      }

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
      // Trưởng bộ môn không thấy đề Nháp nên không có trạng thái này
      $('f-status').innerHTML =
        '<option value="">Tất cả trạng thái</option>' +
        Object.entries(GiaoDien.STATUS)
          .filter(([k]) => k !== 'Draft')
          .map(([k, v]) => `<option value="${k}">${GiaoDien.maHoaHtml(v.text)}</option>`)
          .join('');
      $('f-status').value = 'Pending'; // mặc định chỉ hiện đề chờ duyệt

      const truyVan = new URLSearchParams(location.search);
      if ([...$('f-status').options].some((o) => o.value === truyVan.get('status')))
        $('f-status').value = truyVan.get('status');
      await taiDuLieu();

      // Mở thẳng một đề: /truongbomon/duyet-de.html?open=3 (từ trang Lịch sử)
      const mo = Number(new URLSearchParams(location.search).get('open'));
      if (mo) moChiTiet(mo);
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
    }
  }

  khoiTao();
}
