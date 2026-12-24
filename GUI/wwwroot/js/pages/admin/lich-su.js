const toi = BoCuc.khoiTao({ title: 'Lịch sử xử lý', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let SO_DONG = 20;
  let trang = 1;
  dieuKhienBang(
    [],
    (n) => {
      SO_DONG = n;
      trang = 1;
      taiDuLieu();
    },
    SO_DONG
  );
  let soYeuCau = 0;

  const DANG_TAI = `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const dongLoi = (loiNhan) =>
    `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function taiDanhMuc() {
    const danhSachNguoiDung = await API.get('/api/users');
    $('f-action').innerHTML =
      '<option value="">Tất cả hành động</option>' +
      Object.entries(Nhan.HISTORY_ACTION)
        .map(([k, v]) => `<option value="${k}">${GiaoDien.maHoaHtml(v.text)}</option>`)
        .join('');
    $('f-status').innerHTML =
      '<option value="">Tất cả trạng thái đích</option>' +
      Object.entries(GiaoDien.STATUS)
        .map(([k, v]) => `<option value="${k}">${GiaoDien.maHoaHtml(v.text)}</option>`)
        .join('');
    $('f-user').innerHTML =
      '<option value="">Tất cả người thực hiện</option>' +
      danhSachNguoiDung
        .map(
          (u) =>
            `<option value="${u.id}">${GiaoDien.maHoaHtml(u.fullName)} (${GiaoDien.maHoaHtml(TEN_VAI_TRO[u.role] || u.role)})</option>`
        )
        .join('');
  }

  // ---------- Nạp lịch sử (lọc và phân trang do server làm) ----------
  async function taiDuLieu() {
    const tu = $('f-from').value;
    const den = $('f-to').value;
    if (tu && den && tu > den) return GiaoDien.baoLoi('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');

    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/admin/history' +
          taoTruyVan({
            action: $('f-action').value,
            status: $('f-status').value,
            userId: $('f-user').value,
            from: tu,
            to: den,
            page: trang,
            pageSize: SO_DONG
          })
      );
      if (soThuTu !== soYeuCau) return;
      hienThi(duLieu);
    } catch (loiGapPhai) {
      if (soThuTu !== soYeuCau) return;
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function hienThi(duLieu) {
    const dangLoc =
      $('f-action').value || $('f-status').value || $('f-user').value || $('f-from').value || $('f-to').value;
    $('summary').textContent = dangLoc ? `Tìm thấy ${duLieu.total} bản ghi` : `Tổng cộng ${duLieu.total} bản ghi`;

    if (duLieu.items.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-clock-history"></i>Không có bản ghi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    $('rows').innerHTML = duLieu.items
      .map((h) => {
        const thayDoi =
          h.fromStatus && h.fromStatus !== h.toStatus
            ? `<div class="flex items-center wrap gap-8">${GiaoDien.nhanTrangThai(h.fromStatus)} <i class="bi bi-arrow-right"></i> ${GiaoDien.nhanTrangThai(h.toStatus)}</div>`
            : GiaoDien.nhanTrangThai(h.toStatus);
        return `
        <tr>
          <td style="white-space: nowrap">${GiaoDien.dinhDangNgayGio(h.createdAt, true)}${h.banPdf ? ' · PDF V' + h.banPdf : h.phienBan ? ' · v' + h.phienBan : ''}</td>
          <td>
            <a href="/admin/de-thi.html?open=${h.examId}"><b>${GiaoDien.maHoaHtml(h.examCode)}</b></a>
            <div class="text-muted" style="font-size: 13px">${GiaoDien.maHoaHtml(h.examTitle)}</div>
          </td>
          <td>${Nhan.taoNhan(Nhan.HISTORY_ACTION, h.action)}</td>
          <td>${thayDoi}</td>
          <td>${GiaoDien.maHoaHtml(h.performerName)}</td>
          <td style="max-width: 320px; white-space: pre-wrap">${h.comment ? GiaoDien.maHoaHtml(h.comment) : '<span class="text-muted">—</span>'}</td>
        </tr>`;
      })
      .join('');

    PhanTrang.hienThi($('pager'), { page: duLieu.page, pageSize: duLieu.pageSize, total: duLieu.total }, (p) => {
      trang = p;
      taiDuLieu();
    });
  }

  // ---------- Lọc: mỗi lần đổi bộ lọc thì quay về trang 1 ----------
  const locLai = () => {
    trang = 1;
    taiDuLieu();
  };
  ['f-action', 'f-status', 'f-user', 'f-from', 'f-to'].forEach((id) => $(id).addEventListener('change', locLai));
  $('clear-filter').addEventListener('click', () => {
    ['f-action', 'f-status', 'f-user', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    locLai();
  });

  taiDanhMuc()
    .then(taiDuLieu)
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
    });
}
