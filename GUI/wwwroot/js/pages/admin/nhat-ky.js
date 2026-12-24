const dangNhap = location.pathname.endsWith('/dang-nhap.html');
const toi = BoCuc.khoiTao({ title: dangNhap ? 'Lịch sử đăng nhập' : 'Nhật ký hoạt động', roles: ['Admin'] });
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

  const DANG_TAI = `<tr><td colspan="5"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const dongLoi = (loiNhan) =>
    `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiNhan)}</div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function taiDanhMuc() {
    const [danhSachNguoiDung, cacThaoTac] = await Promise.all([
      API.get('/api/users'),
      API.get('/api/admin/logs/actions')
    ]);
    $('f-user').innerHTML =
      '<option value="">Tất cả người dùng</option>' +
      danhSachNguoiDung
        .map(
          (u) =>
            `<option value="${u.id}">${GiaoDien.maHoaHtml(u.fullName)} (${GiaoDien.maHoaHtml(TEN_VAI_TRO[u.role] || u.role)})</option>`
        )
        .join('');
    // Chỉ liệt kê những hành động đã từng xảy ra
    $('f-action').innerHTML =
      '<option value="">Tất cả hành động</option>' +
      cacThaoTac
        .filter((a) => !dangNhap || ['Login', 'LoginFailed', 'LoginBlocked', 'Logout'].includes(a))
        .map(
          (a) =>
            `<option value="${GiaoDien.maHoaHtml(a)}">${GiaoDien.maHoaHtml(Nhan.vanBan(Nhan.LOG_ACTION, a))}</option>`
        )
        .join('');
  }

  // ---------- Nạp nhật ký ----------
  async function taiDuLieu() {
    const tu = $('f-from').value;
    const den = $('f-to').value;
    if (tu && den && tu > den) return GiaoDien.baoLoi('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');

    const soThuTu = ++soYeuCau;
    $('rows').innerHTML = DANG_TAI;
    try {
      const duLieu = await API.get(
        '/api/admin/logs' +
          taoTruyVan({
            dangNhap,
            ketQua: $('f-kq').value,
            keyword: $('kw').value.trim(),
            action: $('f-action').value,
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
      $('f-kq').value ||
      $('kw').value.trim() ||
      $('f-action').value ||
      $('f-user').value ||
      $('f-from').value ||
      $('f-to').value;
    $('summary').textContent = dangLoc ? `Tìm thấy ${duLieu.total} bản ghi` : `Tổng cộng ${duLieu.total} bản ghi`;

    if (duLieu.items.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-journal-text"></i>Không có bản ghi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    $('rows').innerHTML = duLieu.items
      .map(
        (l) => `
      <tr>
        <td style="white-space: nowrap">${GiaoDien.dinhDangNgayGio(l.createdAt, true)}</td>
        <td>${l.userName ? GiaoDien.maHoaHtml(l.userName) : '<span class="text-muted">Không xác định</span>'}</td>
        <td>${Nhan.taoNhan(Nhan.LOG_ACTION, l.action)}
        ${l.ketQua ? `<small style="color:var(--${l.ketQua >= 400 ? 'danger' : 'success'})">${l.ketQua >= 400 ? 'Thất bại' : 'Thành công'} · ${l.ketQua}</small>` : ''}</td>
        <td style="max-width: 420px">${l.detail ? GiaoDien.maHoaHtml(l.detail) : '<span class="text-muted">—</span>'}</td>
        <td class="text-muted">${GiaoDien.maHoaHtml(l.ipAddress || '—')}
        <small title="${GiaoDien.maHoaHtml(l.thietBi || '')}">${thietBi(l.thietBi)}</small>
        ${l.maPhien ? `<button class="btn btn-secondary btn-sm" data-phien="${GiaoDien.maHoaHtml(l.maPhien)}" title="Lọc hoạt động của phiên này">Phiên ${GiaoDien.maHoaHtml(l.maPhien.slice(0, 8))}</button>` : ''}</td>
      </tr>`
      )
      .join('');

    PhanTrang.hienThi($('pager'), { page: duLieu.page, pageSize: duLieu.pageSize, total: duLieu.total }, (p) => {
      trang = p;
      taiDuLieu();
    });
  }

  function thietBi(chuoi = '') {
    if (!chuoi) return '';
    const trinhDuyet = /Edg/.test(chuoi)
      ? 'Edge'
      : /Firefox/.test(chuoi)
        ? 'Firefox'
        : /Chrome/.test(chuoi)
          ? 'Chrome'
          : /Safari/.test(chuoi)
            ? 'Safari'
            : 'Khác';
    const he = /Windows|Android|iPhone|iPad|Macintosh|Linux/.exec(chuoi)?.[0] || '';
    return [trinhDuyet, he].filter(Boolean).join(' · ');
  }
  $('kw').value = new URLSearchParams(location.search).get('phien') || '';
  $('rows').onclick = (e) => {
    const ma = e.target.closest('[data-phien]')?.dataset.phien;
    if (ma) location.href = '/admin/nhat-ky.html?phien=' + encodeURIComponent(ma);
  };
  // ---------- Lọc ----------
  const locLai = () => {
    trang = 1;
    taiDuLieu();
  };
  $('kw').addEventListener('input', GiaoDien.triHoan(locLai, 300));
  ['f-kq', 'f-action', 'f-user', 'f-from', 'f-to'].forEach((id) => $(id).addEventListener('change', locLai));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-kq', 'f-action', 'f-user', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    locLai();
  });
  $('refresh').addEventListener('click', () => {
    taiDanhMuc().then(taiDuLieu);
  });

  taiDanhMuc()
    .then(taiDuLieu)
    .catch((loiGapPhai) => {
      GiaoDien.baoLoi(loiGapPhai.message);
      $('rows').innerHTML = dongLoi(loiGapPhai.message);
    });
}
