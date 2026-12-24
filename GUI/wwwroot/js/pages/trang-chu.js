import { hoatDong, cacTrang } from '../hoat-dong.js';
const nguoiDung = BoCuc.khoiTao({ title: 'Trang chủ' });
if (nguoiDung) batDau(nguoiDung);

async function batDau({ role: vaiTro, fullName: hoTen }) {
  const $ = (id) => document.getElementById(id);
  $('hello').textContent = 'Xin chào, ' + hoTen;
  $('role').textContent = TEN_VAI_TRO[vaiTro] || vaiTro;
  const trinhDon = BoCuc.trinhDonCho(vaiTro).filter((x) => x.ready);
  const cacTrangThai = {
    GiaoVien: ['Draft', 'NeedsRevision', 'Pending', 'Approved'],
    TruongBoMon: ['Pending', 'NeedsRevision', 'Approved', 'Printed'],
    KhaoThi: ['Approved', 'ReadyToPrint', 'Printed']
  };
  const tapTrung = {
    GiaoVien: ['NeedsRevision', 'Draft'],
    TruongBoMon: ['Pending'],
    KhaoThi: ['Approved', 'ReadyToPrint']
  };
  const hanhDong = vaiTro === 'GiaoVien' ? trinhDon.find((x) => x.href.endsWith('soan-de.html')) : trinhDon[0];
  $('sub').innerHTML =
    `<a class="btn" href="${hanhDong.href}"><i class="bi bi-${hanhDong.icon}"></i>${hanhDong.text}<i class="bi bi-arrow-right"></i></a>`;
  $('features').innerHTML = trinhDon
    .map(
      (mucHienTai) =>
        `<a class="card feature" href="${mucHienTai.href}"><div class="feature-icon"><i class="bi bi-${mucHienTai.icon}"></i></div><div><h3>${mucHienTai.text}</h3><p>${mucHienTai.desc}</p></div><i class="bi bi-arrow-up-right shortcut"></i></a>`
    )
    .join('');
  try {
    const [cacDong, thongKe, cacDotThi] = await Promise.all([
      hoatDong(vaiTro),
      vaiTro === 'Admin' ? API.get('/api/admin/stats') : null,
      API.get('/api/exam-periods').catch(() => null)
    ]);
    const chiSoThongKe = thongKe
      ? Object.entries({
          totalUsers: '/admin/nguoi-dung.html',
          totalDepartments: '/admin/bo-mon.html',
          totalSubjects: '/admin/mon-hoc.html',
          totalExams: '/admin/de-thi.html'
        }).map(([k, duongDanTrang]) => {
          const muc = trinhDon.find((x) => x.href === duongDanTrang);
          return [muc.text, thongKe[k], muc.icon, muc.href];
        })
      : cacTrangThai[vaiTro].map((s) => [
          GiaoDien.STATUS[s].text,
          cacDong.filter((x) => x.status === s).length,
          GiaoDien.STATUS[s].icon,
          cacTrang[vaiTro] + '?status=' + s
        ]);
    const canLam = cacDong
      .filter((x) => tapTrung[vaiTro]?.includes(x.status))
      .sort((a, b) => tapTrung[vaiTro].indexOf(a.status) - tapTrung[vaiTro].indexOf(b.status));
    const ganDay = (canLam.length ? canLam : cacDong).slice(0, 5);
    const mo = cacDotThi
      ?.filter((x) => !x.isClosed)
      .sort((a, b) => (a.endDate || 'z').localeCompare(b.endDate || 'z'))
      .slice(0, 4);
    $('work').innerHTML =
      `<div class="stat-grid">${chiSoThongKe.map(([nhan, giaTri, bieuTuong, duongDan], i) => `<a class="stat-card card" href="${duongDan}"><span class="stat-icon ${['blue', 'teal', 'purple', 'amber'][i]}"><i class="bi bi-${bieuTuong}"></i></span><div><div class="stat-label">${nhan}</div><div class="stat-num">${giaTri ?? '—'}</div></div></a>`).join('')}</div>
 <div class="work-grid"><article class="card card-body"><div class="panel-title"><h3>${thongKe ? 'Hoạt động gần đây' : canLam.length ? 'Đề cần xử lý' : 'Cập nhật gần đây'}</h3><a href="${thongKe ? '/admin/lich-su.html' : cacTrang[vaiTro]}">Xem tất cả <i class="bi bi-arrow-right"></i></a></div>
 <div class="feed">${ganDay.map((x) => `<a href="${x.href}"><div><b>${GiaoDien.maHoaHtml(x.title)}</b><small>${GiaoDien.maHoaHtml(x.person || x.subject)} · ${GiaoDien.dinhDangNgayGio(x.date)}</small></div>${thongKe ? Nhan.taoNhan(Nhan.HISTORY_ACTION, x.action) : GiaoDien.nhanTrangThai(x.status)}</a>`).join('') || '<p class="empty">Chưa có đề thi.</p>'}</div></article>
 <article class="card card-body"><h3><i class="bi bi-calendar3"></i> Đợt thi đang mở</h3>${mo?.map((p) => `<div class="period-line"><b>${GiaoDien.maHoaHtml(p.name)}</b><small>${GiaoDien.maHoaHtml(p.academicYear)} · ${GiaoDien.dinhDangNgay(p.startDate)} – ${GiaoDien.dinhDangNgay(p.endDate)}</small></div>`).join('') || `<p class="text-muted">${cacDotThi ? 'Chưa có đợt thi đang mở.' : 'Không tải được đợt thi.'}</p>`}</article></div>`;
  } catch (loiGapPhai) {
    $('work').textContent = 'Không tải được dữ liệu tổng hợp. ' + loiGapPhai.message;
  }
}
