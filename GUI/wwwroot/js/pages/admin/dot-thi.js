const toi = BoCuc.khoiTao({ title: 'Đợt thi', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);
  let cacDotThi = [];
  let maDangSua = null;

  const HOC_KY = { 1: 'Học kỳ 1', 2: 'Học kỳ 2', 3: 'Học kỳ hè' };
  const DANG_TAI = `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // Ngày từ server có dạng 2026-12-15T00:00:00, ô nhập ngày cần dạng 2026-12-15
  const ngayNhap = (s) => (s ? s.slice(0, 10) : '');

  function chuThoiGian(p) {
    if (p.startDate && p.endDate)
      return `${GiaoDien.dinhDangNgay(p.startDate)} - ${GiaoDien.dinhDangNgay(p.endDate)}`;
    if (p.startDate) return `Từ ${GiaoDien.dinhDangNgay(p.startDate)}`;
    if (p.endDate) return `Đến ${GiaoDien.dinhDangNgay(p.endDate)}`;
    return '<span class="text-muted">—</span>';
  }

  // ---------- Nạp dữ liệu ----------
  async function taiDuLieu() {
    $('rows').innerHTML = DANG_TAI;
    try {
      cacDotThi = await API.get('/api/exam-periods');
      hienThi();
    } catch (loiGapPhai) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const dongTrongTrang = danhMuc(['name', 'academicYear', 'semester', 'startDate', 'isClosed'], hienThi);
  function hienThi() {
    const tuKhoaTimKiem = $('kw').value.trim().toLowerCase();
    const trangThaiDe = $('f-status').value;
    const danhSach = cacDotThi.filter(
      (p) =>
        (!tuKhoaTimKiem ||
          p.name.toLowerCase().includes(tuKhoaTimKiem) ||
          p.academicYear.includes(tuKhoaTimKiem)) &&
        (!trangThaiDe || (trangThaiDe === 'closed') === p.isClosed)
    );

    $('summary').textContent =
      danhSach.length === cacDotThi.length
        ? `Tổng cộng ${cacDotThi.length} đợt thi`
        : `Hiển thị ${danhSach.length} / ${cacDotThi.length} đợt thi`;

    if (danhSach.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-calendar-event"></i>Không có đợt thi phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = dongTrongTrang(danhSach)
      .map(
        (p) => `
      <tr>
        <td><b>${GiaoDien.maHoaHtml(p.name)}</b></td>
        <td>${GiaoDien.maHoaHtml(p.academicYear)}</td>
        <td>${GiaoDien.maHoaHtml(HOC_KY[p.semester] || p.semester)}</td>
        <td>${chuThoiGian(p)}</td>
        <td>${
          p.isClosed
            ? '<span class="badge badge-gray"><i class="bi bi-lock-fill"></i>Đã đóng</span>'
            : '<span class="badge badge-green"><i class="bi bi-unlock"></i>Đang mở</span>'
        }</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${p.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="close" data-id="${p.id}" title="${p.isClosed ? 'Mở lại đợt thi' : 'Đóng đợt thi'}">
            <i class="bi bi-${p.isClosed ? 'unlock' : 'lock'}"></i>
          </button>
        </td>
      </tr>`
      )
      .join('');
  }

  // ---------- Hộp thoại ----------
  const { moHopThoai, dongHopThoai } = GiaoDien;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') dongHopThoai('period-modal');
  });

  function moBieuMau(p) {
    maDangSua = p ? p.id : null;
    $('pm-title').textContent = p ? 'Sửa đợt thi' : 'Thêm đợt thi';
    $('p-name').value = p ? p.name : '';
    $('p-year').value = p ? p.academicYear : '';
    $('p-sem').value = p ? String(p.semester) : '';
    $('p-start').value = p ? ngayNhap(p.startDate) : '';
    $('p-end').value = p ? ngayNhap(p.endDate) : '';
    moHopThoai('period-modal');
    $('p-name').focus();
  }
  $('add-btn').addEventListener('click', () => moBieuMau(null));

  $('period-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const ten = $('p-name').value.trim();
    const namHoc = $('p-year').value.trim();
    const hocKy = Number($('p-sem').value);
    const ngayBatDau = $('p-start').value || null;
    const ngayKetThuc = $('p-end').value || null;

    if (!ten) return GiaoDien.loiTruong('p-name', 'Vui lòng nhập tên đợt thi');

    const m = namHoc.match(/^(\d{4})-(\d{4})$/);
    if (!m || Number(m[2]) !== Number(m[1]) + 1)
      return GiaoDien.loiTruong('p-year', 'Năm học phải có dạng 2026-2027 (hai năm liên tiếp)');
    if (!hocKy) return GiaoDien.loiTruong('p-sem', 'Vui lòng chọn học kỳ');
    if (ngayBatDau && ngayKetThuc && ngayKetThuc < ngayBatDau)
      return GiaoDien.loiTruong('p-end', 'Ngày kết thúc phải sau hoặc bằng ngày bắt đầu');

    const noiDungGui = {
      name: ten,
      academicYear: namHoc,
      semester: hocKy,
      startDate: ngayBatDau,
      endDate: ngayKetThuc
    };
    const nut = $('pm-submit');
    GiaoDien.datTrangThaiTai(nut, true, 'Đang lưu...');
    try {
      if (maDangSua) {
        await API.put(`/api/exam-periods/${maDangSua}`, noiDungGui);
        GiaoDien.thanhCong('Đã cập nhật đợt thi');
      } else {
        await API.post('/api/exam-periods', noiDungGui);
        GiaoDien.thanhCong('Đã thêm đợt thi');
      }
      dongHopThoai('period-modal');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      GiaoDien.datTrangThaiTai(nut, false);
    }
  });

  // ---------- Đóng / mở lại ----------
  async function doiTrangThaiDong(p) {
    const dangDong = !p.isClosed;
    const thanhCong = await GiaoDien.xacNhan({
      title: dangDong ? 'Đóng đợt thi' : 'Mở lại đợt thi',
      message: dangDong
        ? `Đóng đợt thi "${p.name}"? Giáo viên sẽ không gắn đề mới vào đợt này được nữa.`
        : `Mở lại đợt thi "${p.name}"?`,
      confirmText: dangDong ? 'Đóng' : 'Mở lại',
      danger: dangDong
    });
    if (!thanhCong) return;

    try {
      await API.put(`/api/exam-periods/${p.id}/close`, { isClosed: dangDong });
      GiaoDien.thanhCong(dangDong ? 'Đã đóng đợt thi' : 'Đã mở lại đợt thi');
      taiDuLieu();
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const nut = e.target.closest('button[data-act]');
    if (!nut) return;
    const p = cacDotThi.find((x) => x.id === Number(nut.dataset.id));
    if (!p) return;
    if (nut.dataset.act === 'edit') moBieuMau(p);
    else if (nut.dataset.act === 'close') doiTrangThaiDong(p);
  });

  $('kw').addEventListener('input', GiaoDien.triHoan(hienThi, 200));
  $('f-status').addEventListener('change', hienThi);

  taiDuLieu();
}
