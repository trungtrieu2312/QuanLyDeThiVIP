import { xemPdf } from '../../tai-lieu.js';
const toi = BoCuc.khoiTao({ title: 'Tra cứu và in đề', roles: ['KhaoThi'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let SO_DONG = 10;
  const CAC_COT = 8;
  const TRANG_THAI_HIEN_THI = ['Pending', 'NeedsRevision', 'Approved', 'ReadyToPrint', 'Printed'];

  let tatCa = [];
  let trang = 1;
  const sapXepDong = dieuKhienBang(
    ['code', 'title', (e) => bangBoMon[e.departmentId], 'examPeriodName', 'questionCount', 'status', 'approvedAt'],
    (n) => {
      SO_DONG = n;
      trang = 1;
      hienThi();
    },
    SO_DONG
  );
  let soYeuCau = 0;
  let bangBoMon = {};
  let deHienTai = null; // đề đang mở trong hộp thoại
  let daHopLe = false; // đã chạy kiểm tra hợp lệ và đạt (trong lần mở hộp thoại này)
  let dangXuLy = false; // đang xử lý, chống bấm nút hai lần

  const DANG_TAI = `<tr><td colspan="${CAC_COT}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const dongLoi = (loiNhan) =>
    `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  // ---------- Danh sách đề ----------
  async function taiDuLieu() {
    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/printing' +
          taoTruyVan({
            namHoc: $('nam').value,
            hocKy: $('ky').value,
            maKhoa: $('khoa').value,
            maBoMon: $('bo-mon').value,
            giaoVien: $('giao-vien').value,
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

  function nutThaoTac(e) {
    if (['Pending', 'NeedsRevision'].includes(e.status))
      return `<button class="btn btn-sm btn-secondary" data-id="${e.id}">Xem đề</button>`;
    if (e.status === 'Approved')
      return `<button class="btn btn-sm" data-id="${e.id}"><i class="bi bi-shield-check"></i> Kiểm tra</button>`;
    if (e.status === 'ReadyToPrint')
      return `<button class="btn btn-sm btn-success" data-id="${e.id}"><i class="bi bi-printer"></i> In / xuất PDF</button>`;
    return `<button class="btn btn-sm btn-secondary" data-id="${e.id}"><i class="bi bi-printer"></i> In lại</button>`;
  }

  function hienThi() {
    const trangThai = $('f-status').value;
    const dangLoc =
      ['nam', 'ky', 'khoa', 'bo-mon', 'giao-vien'].some((id) => $(id).value) ||
      $('kw').value.trim() ||
      $('f-subject').value ||
      $('f-period').value;

    // Đề đã duyệt chờ kiểm tra: đề duyệt sớm nhất đứng đầu
    const danhSach =
      trangThai === 'Approved'
        ? [...tatCa].sort((a, b) => (a.approvedAt || '').localeCompare(b.approvedAt || ''))
        : tatCa;

    if (trangThai === 'Approved' && !dangLoc) {
      $('summary').textContent = danhSach.length
        ? `Có ${danhSach.length} đề đã duyệt đang chờ kiểm tra`
        : 'Không có đề nào đang chờ kiểm tra';
    } else {
      $('summary').textContent =
        dangLoc || trangThai ? `Tìm thấy ${danhSach.length} đề thi` : `Có ${danhSach.length} đề thi đã gửi`;
    }

    if (danhSach.length === 0) {
      const loiNhan =
        trangThai === 'Approved' && !dangLoc ? 'Hiện không có đề nào chờ kiểm tra' : 'Không có đề thi phù hợp';
      $('rows').innerHTML =
        `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-${trangThai === 'Approved' ? 'check2-circle' : 'files'}"></i>${loiNhan}</div></td></tr>`;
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
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(e.subjectCode)} · ${GiaoDien.maHoaHtml(e.subjectName)} · ${GiaoDien.maHoaHtml(e.creatorName)}</div>
        </td>
        <td>${GiaoDien.maHoaHtml(bangBoMon[e.departmentId] || '—')}</td>
        <td>${e.examPeriodName ? GiaoDien.maHoaHtml(e.examPeriodName + ' · HK' + e.hocKy + ' · ' + e.namHoc) : '<span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Thiếu</span>'}</td>
        <td>${e.banPdf ? 'PDF V' + e.banPdf : e.questionCount}</td>
        <td>${GiaoDien.nhanTrangThai(e.status)}</td>
        <td>${GiaoDien.dinhDangNgayGio(e.approvedAt)}</td>
        <td class="actions">${nutThaoTac(e)}</td>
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
    if (e.key === 'Escape') dongHopThoai('detail-modal');
  });

  // ---------- Kết quả kiểm tra hợp lệ ----------
  function hienKetQuaKiemTra(ketQua) {
    const thanhCong = ketQua.isValid;
    $('val-box').innerHTML = `
      <div class="alert alert-${thanhCong ? 'success' : 'error'}">
        <i class="bi bi-${thanhCong ? 'check-circle-fill' : 'x-circle-fill'}"></i>
        <div><b>${thanhCong ? 'Đề hợp lệ, đạt cả 4 mục kiểm tra' : 'Đề chưa hợp lệ, cần xử lý các mục không đạt'}</b></div>
      </div>
      <ul style="list-style: none; margin: 0; padding: 0">
        ${ketQua.items
          .map(
            (i) => `
          <li class="flex gap-8" style="padding: 8px 0; border-bottom: 1px solid var(--border)">
            <i class="bi bi-${i.passed ? 'check-circle-fill' : 'x-circle-fill'}"
               style="color: var(--${i.passed ? 'success' : 'danger'}); font-size: 18px"></i>
            <div>
              <b>${GiaoDien.maHoaHtml(i.name)}</b>
              <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(i.message)}</div>
            </div>
          </li>`
          )
          .join('')}
      </ul>`;
  }

  async function taiLaiLichSu(id) {
    try {
      const lichSu = await API.get(`/api/printing/${id}/history`);
      $('hist-box').innerHTML = HienThiDe.taoHtmlLichSu(lichSu);
    } catch {
      /* không quan trọng, giữ nguyên phần cũ */
    }
  }

  // ---------- Mở hộp thoại xử lý đề ----------
  async function moChiTiet(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    deHienTai = null;
    daHopLe = false;
    moHopThoai('detail-modal');

    try {
      const [deThi, lichSu] = await Promise.all([
        API.get(`/api/printing/${id}`),
        API.get(`/api/printing/${id}/history`)
      ]);
      deHienTai = deThi;

      const daDuyet = deThi.status === 'Approved';
      const coTheIn = deThi.status === 'ReadyToPrint' || deThi.status === 'Printed';

      // Phần kiểm tra và xác nhận
      const mucKiemTra = `
        <div class="section-title"><i class="bi bi-shield-check"></i> ${daDuyet ? 'Kiểm tra và xác nhận đủ điều kiện in' : 'Kiểm tra hợp lệ'}</div>
        <div id="val-box"><div class="text-muted">Chưa kiểm tra. Bảng kiểm tra gồm 4 mục: trạng thái duyệt, đủ thông tin, đúng định dạng, đúng cấu trúc.</div></div>
        <div class="flex gap-8 wrap mt-16">
          <button type="button" class="btn btn-secondary" id="btn-validate"><i class="bi bi-shield-check"></i> ${daDuyet ? 'Kiểm tra hợp lệ' : 'Kiểm tra lại'}</button>
          ${daDuyet ? `<button type="button" class="btn btn-success" id="btn-ready" disabled><i class="bi bi-check2-circle"></i> Xác nhận đủ điều kiện in</button>` : ''}
        </div>
        ${daDuyet ? '<div class="hint">Nút xác nhận chỉ sáng lên sau khi bảng kiểm tra đạt cả 4 mục. Hệ thống vẫn kiểm tra lại một lần nữa khi xác nhận.</div>' : ''}`;

      // Phần in và xuất PDF
      let vungIn;
      if (coTheIn) {
        const cacMa = deThi.banPdf ? [] : await API.get('/api/ma-de/' + id);
        vungIn = `
          <div class="section-title"><i class="bi bi-printer"></i> In / xuất PDF</div>
          <div class="form-row">
            <div class="form-group">
              <label for="p-copies">Số bản</label>
              <input id="p-copies" type="number" min="1" max="500" value="1" class="form-control">
            </div>
            <div class="form-group">
              <label>Kiểu xuất</label>
              <div class="flex gap-12 wrap" style="padding-top: 8px">
                <label class="flex items-center gap-8"><input type="radio" name="p-type" value="PDF" checked> Tải file PDF</label>
                <label class="flex items-center gap-8"><input type="radio" name="p-type" value="Print"> Mở để in</label>
              </div>
            </div>
          </div>
          ${deThi.status === 'Printed' ? '<label>Lý do in hoặc xuất lại<input class="form-control" maxlength="300" id="ly-do" required></label>' : ''}
          ${cacMa.length?'<label>Mã đề<select class="form-control" id="ma-in">'+cacMa.map(x=>'<option>'+x.ma+'</option>').join('')+'</select></label>':''}
          <button type="button" class="btn" id="btn-print"><i class="bi bi-printer"></i> In / xuất PDF</button>
          <div class="hint">
            Hệ thống chỉ xuất tệp đề. Số bản được ghi vào nhật ký, còn số tờ in thực tế chọn ở hộp thoại in.
            ${deThi.status === 'ReadyToPrint' ? 'Lần xuất đầu tiên sẽ chuyển đề sang trạng thái Đã in.' : 'Đề đã in vẫn in lại được, mỗi lần đều được ghi vào lịch sử.'}
          </div>`;
      } else {
        vungIn = `
          <div class="section-title"><i class="bi bi-printer"></i> In / xuất PDF</div>
          <div class="text-muted">Cần xác nhận đủ điều kiện in trước khi in hoặc xuất PDF.</div>`;
      }

      $('dt-title').textContent = `${deThi.code} - ${deThi.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${HienThiDe.thongTin('Trạng thái', GiaoDien.nhanTrangThai(deThi.status))}
          ${HienThiDe.thongTin('Môn học', GiaoDien.maHoaHtml(deThi.subjectCode + ' · ' + deThi.subjectName))}
          ${HienThiDe.thongTin('Bộ môn', GiaoDien.maHoaHtml(bangBoMon[deThi.departmentId] || '—'))}
          ${HienThiDe.thongTin('Giáo viên soạn', GiaoDien.maHoaHtml(deThi.creatorName))}
          ${HienThiDe.thongTin('Đợt thi', deThi.examPeriodName ? GiaoDien.maHoaHtml(deThi.examPeriodName) : '<span class="badge badge-red">Thiếu</span>')}
          ${HienThiDe.thongTin('Loại đề', GiaoDien.maHoaHtml(Nhan.EXAM_TYPE[deThi.examType] || deThi.examType))}
          ${HienThiDe.thongTin('Thời gian làm bài', deThi.durationMinutes + ' phút')}
          ${deThi.banPdf ? HienThiDe.thongTin('Bản PDF', 'V' + deThi.banPdf + ' · ' + deThi.totalScore + ' điểm') : HienThiDe.thongTin('Số câu / tổng điểm', `${deThi.questions.length} câu / ${deThi.totalScore} điểm`)}
          ${HienThiDe.thongTin('Duyệt lúc', GiaoDien.dinhDangNgayGio(deThi.approvedAt))}
        </div>
        ${deThi.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${GiaoDien.maHoaHtml(deThi.notes)}</div></div>` : ''}

        ${daDuyet || coTheIn ? mucKiemTra : ''}
        ${vungIn}

        ${
          deThi.banPdf
            ? '<div id="tai-lieu"></div>'
            : `<details class="mt-24">
          <summary style="cursor: pointer; font-weight: 600"><i class="bi bi-list-ol"></i> Xem nội dung đề (${deThi.questions.length} câu)</summary>
          <div class="mt-16">${deThi.questions.length ? deThi.questions.map(HienThiDe.taoHtmlCauHoi).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}</div>
        </details>`
        }

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        <div id="hist-box">${HienThiDe.taoHtmlLichSu(lichSu)}</div>`;

      if (deThi.banPdf) xemPdf($('tai-lieu'), deThi);
      $('btn-validate')?.addEventListener('click', kiemTraDuLieu);
      if ($('btn-ready')) $('btn-ready').addEventListener('click', danhDauSanSang);
      if ($('btn-print')) $('btn-print').addEventListener('click', thucHienIn);
    } catch (loiGapPhai) {
      dongHopThoai('detail-modal');
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  // ---------- Kiểm tra tính hợp lệ ----------
  async function kiemTraDuLieu() {
    if (dangXuLy || !deHienTai) return;
    dangXuLy = true;
    const nut = $('btn-validate');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang kiểm tra...');
    try {
      const ketQua = await API.post(`/api/printing/${deHienTai.id}/validate`);
      hienKetQuaKiemTra(ketQua);
      daHopLe = ketQua.isValid;
      if ($('btn-ready')) $('btn-ready').disabled = !daHopLe;
      taiLaiLichSu(deHienTai.id); // mỗi lần kiểm tra đều được ghi vào lịch sử
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
      dangXuLy = false;
    }
  }

  // ---------- Xác nhận đủ điều kiện in ----------
  async function danhDauSanSang() {
    if (dangXuLy || !deHienTai || !daHopLe) return;
    const thanhCong = await GiaoDien.xacNhan({
      title: 'Xác nhận đủ điều kiện in',
      message: `Xác nhận đề ${deHienTai.code} đã kiểm tra hợp lệ và sẵn sàng để in?`,
      confirmText: 'Xác nhận'
    });
    if (!thanhCong) return;

    dangXuLy = true;
    const nut = $('btn-ready');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang xử lý...');
    try {
      await API.post(`/api/printing/${deHienTai.id}/ready`);
      GiaoDien.thanhCong('Đề đã sẵn sàng để in');
      dangXuLy = false;
      await moChiTiet(deHienTai.id); // tải lại: đề chuyển sang Sẵn sàng in, hiện phần in
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
      GiaoDien.datTrangThaiTai(nut, false);
      dangXuLy = false;
      if (loiGapPhai.status === 409) {
        dongHopThoai('detail-modal');
        taiDuLieu();
      }
    }
  }

  // ---------- In / xuất PDF ----------
  function luuTep(duLieuTep, tenTep) {
    const url = URL.createObjectURL(duLieuTep);
    const a = document.createElement('a');
    a.href = url;
    a.download = tenTep;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  }

  async function thucHienIn() {
    if (dangXuLy || !deHienTai) return;

    const soBan = Number($('p-copies').value);
    if (!Number.isInteger(soBan) || soBan < 1 || soBan > 500)
      return GiaoDien.baoLoi('Số bản phải là số nguyên từ 1 đến 500');
    const lyDo = $('ly-do')?.value.trim();
    if ($('ly-do') && !lyDo) return GiaoDien.loiTruong('ly-do', 'Nhập lý do in lại');
    const loai = document.querySelector('input[name="p-type"]:checked').value; // PDF | Print

    // Cửa sổ mới phải được mở NGAY khi bấm nút (trước khi chờ máy chủ),
    // nếu không trình duyệt sẽ coi là cửa sổ quảng cáo và chặn
    let cuaSo = null;
    if (loai === 'Print') {
      cuaSo = window.open('', '_blank');
      if (!cuaSo)
        return GiaoDien.baoLoi(
          'Trình duyệt đang chặn cửa sổ mới. Hãy cho phép cửa sổ bật lên của trang này, hoặc chọn "Tải file PDF".'
        );
      cuaSo.document.write('<p style="font-family: sans-serif; padding: 24px">Đang tạo file PDF...</p>');
    }

    dangXuLy = true;
    const nut = $('btn-print');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang tạo PDF...');
    try {
      const { blob: duLieuTep } = await taiTep(
        `/api/printing/${deHienTai.id}/pdf` + taoTruyVan({ copies: soBan, outputType: loai, lyDo, ma: $("ma-in")?.value })
      );

      if (loai === 'Print') {
        cuaSo.location.href = URL.createObjectURL(duLieuTep); // mở trình xem PDF, bấm Ctrl + P để in
        GiaoDien.thanhCong('Đã mở đề ở cửa sổ mới, bấm Ctrl + P để in');
      } else {
        luuTep(duLieuTep, deHienTai.code + '.pdf');
        GiaoDien.thanhCong('Đã xuất file PDF');
      }

      dangXuLy = false;
      await moChiTiet(deHienTai.id); // tải lại: lần in đầu đề chuyển sang Đã in, lịch sử có thêm dòng
      taiDuLieu();
    } catch (loiGapPhai) {
      if (cuaSo) cuaSo.close();
      GiaoDien.baoLoi(loiGapPhai.message);
      GiaoDien.datTrangThaiTai(nut, false);
      dangXuLy = false;
    }
  }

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
    ['f-subject', 'f-period', 'nam', 'ky', 'khoa', 'bo-mon', 'giao-vien'].forEach((id) => {
      $(id).value = '';
    });
    $('f-status').value = '';
    taiDuLieu();
  });

  // ---------- Chạy lần đầu ----------
  async function khoiTao() {
    try {
      const [danhSachBoMon, cacMonHoc, cacDotThi] = await Promise.all([
        API.get('/api/departments'),
        API.get('/api/subjects'),
        API.get('/api/exam-periods')
      ]);
      danhSachBoMon.forEach((d) => {
        bangBoMon[d.id] = d.name;
      });

      const cacDe = await API.get('/api/printing');
      function dien(id, ten, danhSach) {
        const cu = $(id).value;
        $(id).replaceChildren(
          new Option('Tất cả ' + ten, ''),
          ...Array.from(new Map(danhSach), ([ma, nhan]) => new Option(nhan, ma))
        );
        if ([...$(id).options].some((o) => o.value === cu)) $(id).value = cu;
      }
      dien(
        'nam',
        'năm học',
        cacDotThi.map((d) => [d.academicYear, d.academicYear])
      );
      dien(
        'khoa',
        'khoa',
        danhSachBoMon.map((d) => [d.maKhoa, d.tenKhoa])
      );
      function dongBo() {
        const khoa = Number($('khoa').value),
          nam = $('nam').value,
          ky = Number($('ky').value);
        const ds = danhSachBoMon.filter((d) => !khoa || d.maKhoa === khoa);
        dien(
          'bo-mon',
          'bộ môn',
          ds.map((d) => [d.id, d.name])
        );
        const bm = Number($('bo-mon').value);
        dien(
          'giao-vien',
          'giáo viên',
          cacDe
            .filter((d) => (!khoa || d.maKhoa === khoa) && (!bm || d.departmentId === bm))
            .map((d) => [d.createdBy, d.creatorName])
        );
        dien(
          'f-subject',
          'môn học',
          cacMonHoc
            .filter((m) => (bm ? m.departmentId === bm : ds.some((d) => d.id === m.departmentId)))
            .map((m) => [m.id, m.code + ' · ' + m.name])
        );
        dien(
          'f-period',
          'đợt thi',
          cacDotThi
            .filter((d) => (!nam || d.academicYear === nam) && (!ky || d.semester === ky))
            .map((d) => [d.id, d.name])
        );
      }
      dongBo();
      for (const id of ['nam', 'ky', 'khoa', 'bo-mon', 'giao-vien'])
        $(id).onchange = () => {
          dongBo();
          taiDuLieu();
        };
      $('clear-filter').addEventListener('click', dongBo);
      $('xuat').onclick = () => {
        const cot = [
          'Mã đề',
          'Tên đề',
          'Giáo viên',
          'Khoa',
          'Bộ môn',
          'Môn',
          'Năm học',
          'Học kỳ',
          'Đợt thi',
          'Trạng thái'
        ];
        const dong = tatCa.map((d) => [
          d.code,
          d.title,
          d.creatorName,
          d.tenKhoa,
          d.tenBoMon,
          d.subjectName,
          d.namHoc,
          d.hocKy,
          d.examPeriodName,
          GiaoDien.STATUS[d.status].text
        ]);
        const baoVe = (x) =>
          '"' +
          String(x ?? '')
            .replace(/^([\s]*[=+@-])/, "'$1")
            .replaceAll('"', '""') +
          '"';
        luuTep(
          new Blob(['\uFEFF' + [cot, ...dong].map((h) => h.map(baoVe).join(',')).join('\r\n')], {
            type: 'text/csv;charset=utf-8'
          }),
          'Danh-sach-de.csv'
        );
      };
      $('f-status').innerHTML =
        '<option value="">Tất cả trạng thái</option>' +
        TRANG_THAI_HIEN_THI.map(
          (k) => `<option value="${k}">${GiaoDien.maHoaHtml(GiaoDien.STATUS[k].text)}</option>`
        ).join('');
      $('f-status').value = '';

      const truyVan = new URLSearchParams(location.search);
      if ([...$('f-status').options].some((o) => o.value === truyVan.get('status')))
        $('f-status').value = truyVan.get('status');
      await taiDuLieu();
      if (Number(truyVan.get('open'))) moChiTiet(Number(truyVan.get('open')));
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
    }
  }

  khoiTao();
}
