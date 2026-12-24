const toi = BoCuc.khoiTao({ title: 'Lịch sử xử lý', roles: ['TruongBoMon'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let SO_DONG = 15;
  const CAC_COT = 6;

  let tatCa = [];
  let trang = 1;
  const sapXepDong = dieuKhienBang(
    ['createdAt', 'examCode', 'subjectName', 'action', 'performerName', 'comment'],
    (n) => {
      SO_DONG = n;
      trang = 1;
      hienThi();
    },
    SO_DONG
  );

  const dongLoi = (loiNhan) =>
    `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  async function taiDuLieu() {
    $('rows').innerHTML =
      `<tr><td colspan="${CAC_COT}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
    try {
      tatCa = await API.get('/api/reviews/history');
      hienThiThongKe();
      trang = 1;
      hienThi();
    } catch (loiGapPhai) {
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  // Ba ô số liệu: tính trên toàn bộ lịch sử, không phụ thuộc bộ lọc
  function hienThiThongKe() {
    const daDuyet = tatCa.filter((h) => h.action === 'Approve').length;
    const biTuChoi = tatCa.filter((h) => h.action === 'Reject').length;
    const cacThe = [
      { icon: 'clock-history', cls: 'blue', num: tatCa.length, label: 'Lần xử lý' },
      { icon: 'check-circle', cls: 'green', num: daDuyet, label: 'Lần duyệt' },
      { icon: 'arrow-return-left', cls: 'red', num: biTuChoi, label: 'Lần yêu cầu chỉnh sửa' }
    ];
    $('stats').innerHTML = cacThe
      .map(
        (c) => `
      <div class="card stat-card">
        <div class="stat-icon ${c.cls}"><i class="bi bi-${c.icon}"></i></div>
        <div><div class="stat-num">${c.num}</div><div class="stat-label">${c.label}</div></div>
      </div>`
      )
      .join('');
  }

  // Lọc ngay trên trình duyệt: lịch sử của một bộ môn không quá nhiều
  function daLoc() {
    const tuKhoaTimKiem = $('kw').value.trim().toLowerCase();
    const hanhDong = $('f-action').value;
    const tu = $('f-from').value; // dạng 2026-11-01
    const den = $('f-to').value;

    return tatCa.filter((h) => {
      const ngay = (h.createdAt || '').slice(0, 10);
      return (
        (!hanhDong || h.action === hanhDong) &&
        (!tu || ngay >= tu) &&
        (!den || ngay <= den) &&
        (!tuKhoaTimKiem ||
          [h.examCode, h.examTitle, h.subjectName, h.performerName].some((x) =>
            (x || '').toLowerCase().includes(tuKhoaTimKiem)
          ))
      );
    });
  }

  function hienThi() {
    const danhSach = daLoc();
    const dangLoc = danhSach.length !== tatCa.length;
    $('summary').textContent = dangLoc
      ? `Tìm thấy ${danhSach.length} / ${tatCa.length} bản ghi`
      : `Tổng cộng ${tatCa.length} bản ghi`;

    if (danhSach.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="${CAC_COT}"><div class="empty"><i class="bi bi-clock-history"></i>${tatCa.length ? 'Không có bản ghi phù hợp' : 'Chưa có đề nào được duyệt hoặc trả về'}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const phanTrang = sapXepDong(danhSach).slice((trang - 1) * SO_DONG, trang * SO_DONG);
    $('rows').innerHTML = phanTrang
      .map(
        (h) => `
      <tr>
        <td style="white-space: nowrap">${GiaoDien.dinhDangNgayGio(h.createdAt)}</td>
        <td>
          <a href="/truongbomon/duyet-de.html?open=${h.examId}"><b>${GiaoDien.maHoaHtml(h.examCode)}</b></a>
          <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(h.examTitle)}</div>
        </td>
        <td>${GiaoDien.maHoaHtml(h.subjectName)}</td>
        <td>${Nhan.taoNhan(Nhan.HISTORY_ACTION, h.action)}</td>
        <td>${GiaoDien.maHoaHtml(h.performerName)}</td>
        <td style="max-width: 320px; white-space: pre-wrap">${h.comment ? GiaoDien.maHoaHtml(h.comment) : '<span class="text-muted">—</span>'}</td>
      </tr>`
      )
      .join('');

    PhanTrang.hienThi($('pager'), { page: trang, pageSize: SO_DONG, total: danhSach.length }, (p) => {
      trang = p;
      hienThi();
    });
  }

  // ---------- Lọc: mỗi lần đổi bộ lọc quay về trang 1 ----------
  const locLai = () => {
    const tu = $('f-from').value;
    const den = $('f-to').value;
    if (tu && den && tu > den) return GiaoDien.baoLoi('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');
    trang = 1;
    hienThi();
  };
  $('kw').addEventListener('input', GiaoDien.triHoan(locLai, 200));
  ['f-action', 'f-from', 'f-to'].forEach((id) => $(id).addEventListener('change', locLai));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-action', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    trang = 1;
    hienThi();
  });
  $('refresh').addEventListener('click', taiDuLieu);

  taiDuLieu();
}
