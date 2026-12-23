const toi = BoCuc.khoiTao({ title: 'Tổng quan', roles: ['Admin'] });
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);

  // Màu cột theo trạng thái đề
  const MAU_TRANG_THAI = {
    Draft: '#94a3b8',
    Pending: '#f59e0b',
    NeedsRevision: '#ef4444',
    Approved: '#22c55e',
    ReadyToPrint: '#3b82f6',
    Printed: '#8b5cf6'
  };

  // Các ô số liệu: key lấy từ GET /api/admin/stats
  const THE_CHUC_NANG = [
    { key: 'totalUsers', icon: 'people', cls: 'blue', label: 'Người dùng', href: '/admin/users.html' },
    { key: 'lockedUsers', icon: 'lock', cls: 'red', label: 'Tài khoản bị khóa', href: null },
    {
      key: 'totalDepartments',
      icon: 'diagram-3',
      cls: 'purple',
      label: 'Bộ môn',
      href: '/admin/departments.html'
    },
    { key: 'totalSubjects', icon: 'book', cls: 'amber', label: 'Môn học', href: '/admin/subjects.html' },
    {
      key: 'totalExamPeriods',
      icon: 'calendar-event',
      cls: 'teal',
      label: 'Đợt thi',
      href: '/admin/exam-periods.html'
    },
    { key: 'totalExams', icon: 'files', cls: 'green', label: 'Đề thi', href: '/admin/exams.html' },
    {
      key: 'printEvents',
      icon: 'printer',
      cls: 'purple',
      label: 'Lượt in / xuất',
      href: '/admin/history.html'
    },
    { key: 'totalCopies', icon: 'stack', cls: 'blue', label: 'Số bản ghi nhận', href: null }
  ];

  function hienThiThe(s) {
    $('stats').innerHTML = THE_CHUC_NANG.map((c) => {
      const benTrong = `
        <div class="stat-icon ${c.cls}"><i class="bi bi-${c.icon}"></i></div>
        <div><div class="stat-num">${Number(s[c.key] || 0).toLocaleString('vi-VN')}</div><div class="stat-label">${c.label}</div></div>`;
      return c.href
        ? `<a class="card stat-card" href="${c.href}">${benTrong}</a>`
        : `<div class="card stat-card">${benTrong}</div>`;
    }).join('');
  }

  // Vẽ biểu đồ cột ngang: items = [{ label, count, color? }]
  function veCot(phanTu, danhSach, mauMacDinh) {
    if (!danhSach.length || danhSach.every((i) => i.count === 0)) {
      phanTu.innerHTML =
        '<div class="empty" style="padding: 24px 0"><i class="bi bi-bar-chart"></i>Chưa có dữ liệu</div>';
      return;
    }
    const toiDa = Math.max(...danhSach.map((i) => i.count));
    phanTu.innerHTML = danhSach
      .map(
        (i) => `
      <div class="bar-row">
        <div class="bar-label" title="${GiaoDien.maHoaHtml(i.label)}">${GiaoDien.maHoaHtml(i.label)}</div>
        <div class="bar-track"><div class="bar-fill" style="width: ${(i.count / toiDa) * 100}%; background: ${i.color || mauMacDinh}"></div></div>
        <div class="bar-count">${i.count}</div>
      </div>`
      )
      .join('');
  }

  let danhSachDeThi = [],
    cacDotThi = [],
    boMon = new Map();
  const nam = $('school-year'),
    dotThi = $('period');
  function tuyChon() {
    const ketQuaTim = cacDotThi.filter((p) => !nam.value || p.academicYear === nam.value);
    dotThi.replaceChildren(new Option('Tất cả đợt thi', ''), ...ketQuaTim.map((p) => new Option(p.name, p.id)));
  }
  function demTheo(cacDong, khoa) {
    const cacSoLuong = new Map();
    for (const dongDuLieu of cacDong) {
      const ten = khoa(dongDuLieu) || 'Chưa xác định';
      cacSoLuong.set(ten, (cacSoLuong.get(ten) || 0) + 1);
    }
    return Array.from(cacSoLuong, ([nhan, soLuong]) => ({ label: nhan, count: soLuong })).sort(
      (a, b) => b.count - a.count
    );
  }
  function bieuDo() {
    const cacMa = new Set(cacDotThi.filter((p) => p.academicYear === nam.value).map((p) => p.id));
    const cacDong = danhSachDeThi.filter(
      (x) =>
        (!nam.value || cacMa.has(x.examPeriodId)) && (!dotThi.value || String(x.examPeriodId) === dotThi.value)
    );
    const cacPhan = demTheo(cacDong, (x) => x.status);
    let viTri = 0;
    const daiMau = cacPhan.map(({ label: nhan, count: soLuong }) => {
      const batDau = viTri;
      viTri += (100 * soLuong) / cacDong.length;
      return `${MAU_TRANG_THAI[nhan] || '#94a3b8'} ${batDau}% ${viTri}%`;
    });
    $('c-status').innerHTML =
      `<div class="ring-wrap"><div class="ring" style="background:conic-gradient(${daiMau.join(',') || '#dae7f3,#dae7f3'})"><b>${cacDong.length}<small>đề thi</small></b></div>
    <div>${cacPhan.map(({ label: nhan, count: soLuong }) => `<div class="legend"><i style="background:${MAU_TRANG_THAI[nhan] || '#94a3b8'}"></i>${GiaoDien.maHoaHtml(GiaoDien.STATUS[nhan]?.text || nhan)} <b>${soLuong}</b></div>`).join('') || 'Chưa có đề'}</div></div>`;
    veCot(
      $('c-dept'),
      demTheo(cacDong, (x) => boMon.get(x.departmentId)),
      '#116fe3'
    );
    veCot($('c-subject'), demTheo(cacDong, (x) => x.subjectName).slice(0, 5), '#0d9488');
    veCot($('c-teacher'), demTheo(cacDong, (x) => x.creatorName).slice(0, 5), '#755ed4');
    veXuHuong(cacDong);
  }
  function veXuHuong(cacDong) {
    const lichSuDe = new Map();
    for (const r of cacDong) {
      const d = GiaoDien.sangNgay(r.createdAt);
      if (!d) continue;
      const thang = d.getFullYear() * 12 + d.getMonth();
      lichSuDe.set(thang, (lichSuDe.get(thang) || 0) + 1);
    }
    const dauRa = $('trend');
    $('delta').textContent = '';
    if (!lichSuDe.size) {
      dauRa.innerHTML = '<div class="empty">Chưa có dữ liệu theo tháng.</div>';
      return;
    }
    const bayGio = new Date();
    const ketThuc =
      nam.value || dotThi.value ? Math.max(...lichSuDe.keys()) : bayGio.getFullYear() * 12 + bayGio.getMonth();
    const diem = Array.from({ length: 12 }, (_, i) => {
      const thang = ketThuc - 11 + i;
      return {
        n: lichSuDe.get(thang) || 0,
        label: `${GiaoDien.themSoKhong((thang % 12) + 1)}/${String(Math.floor(thang / 12)).slice(-2)}`
      };
    });
    const dinh = Math.max(1, ...diem.map((p) => p.n));
    const chenhLech = diem[11].n - diem[10].n;
    $('delta').textContent =
      `${diem[11].label} so với ${diem[10].label}: ${chenhLech > 0 ? '+' : ''}${chenhLech} đề`;
    const dong = diem.map((p, i) => `${i * 67 + 35},${155 - (120 * p.n) / dinh}`).join(' ');
    dauRa.innerHTML = `<svg viewBox="0 0 807 192" role="img" aria-label="Số đề trong 12 tháng"><defs><linearGradient id="fill" x2="0" y2="1"><stop stop-color="#208cf7" stop-opacity=".28"/><stop offset="1" stop-color="#208cf7" stop-opacity=".03"/></linearGradient></defs>
    ${[35, 75, 115, 155].map((y) => `<path d="M35 ${y}h737" stroke="var(--border)" stroke-dasharray="4 4"/>`).join('')}
    <polygon points="35,155 ${dong} 772,155" fill="url(#fill)"/><polyline points="${dong}" fill="none" stroke="#1881f2" stroke-width="3" stroke-linejoin="round"/>
    ${diem.map((p, i) => `<g transform="translate(${35 + 67 * i} 0)" fill="currentColor" text-anchor="middle" font-size="12"><circle cy="${155 - (120 * p.n) / dinh}" r="4" fill="#fff" stroke="#0876eb" stroke-width="3"/><text y="${141 - (120 * p.n) / dinh}">${p.n}</text><text y="180">${p.label}</text></g>`).join('')}</svg>`;
    dauRa.scrollLeft = dauRa.scrollWidth;
  }
  async function taiDuLieu() {
    $('refresh').disabled = true;
    $('sub').textContent = 'Đang tải…';
    try {
      const [thongKe, danhSach, cacCumTu, cacBoMon, lichSu] = await Promise.all(
        [
          '/api/admin/stats',
          '/api/admin/exams',
          '/api/exam-periods',
          '/api/departments',
          '/api/admin/history?page=1&pageSize=5'
        ].map((url) => API.get(url))
      );
      hienThiThe(thongKe);
      veCot(
        $('c-role'),
        (thongKe.usersByRole || []).map((x) => ({ label: TEN_VAI_TRO[x.name] || x.name, count: x.count })),
        '#087ed7'
      );
      danhSachDeThi = danhSach;
      cacDotThi = cacCumTu;
      boMon = new Map(cacBoMon.map((d) => [d.id, d.name]));
      const namCu = nam.value,
        dotCu = dotThi.value;
      nam.replaceChildren(
        new Option('Tất cả năm học', ''),
        ...[...new Set(cacDotThi.map((x) => x.academicYear))]
          .sort()
          .reverse()
          .map((y) => new Option(y, y))
      );
      nam.value = namCu;
      if (nam.selectedIndex < 0) nam.selectedIndex = 0;
      tuyChon();
      dotThi.value = dotCu;
      if (dotThi.selectedIndex < 0) dotThi.selectedIndex = 0;
      bieuDo();
      $('recent').innerHTML =
        (lichSu.items || [])
          .map(
            (x) =>
              `<a href="/admin/exams.html?open=${x.examId}"><div><b>${GiaoDien.maHoaHtml(x.examCode)} · ${GiaoDien.maHoaHtml(x.performerName)}</b><small>${GiaoDien.dinhDangNgayGio(x.createdAt)}</small></div>${Nhan.taoNhan(Nhan.HISTORY_ACTION, x.action)}</a>`
          )
          .join('') || 'Chưa có hoạt động';
      $('sub').textContent = 'Cập nhật lúc ' + GiaoDien.dinhDangNgayGio(new Date());
    } catch (loiGapPhai) {
      $('sub').textContent = 'Không tải được thống kê';
      $('stats').replaceChildren();
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      $('refresh').disabled = false;
    }
  }
  nam.onchange = () => {
    tuyChon();
    bieuDo();
  };
  dotThi.onchange = bieuDo;
  $('refresh').onclick = taiDuLieu;
  taiDuLieu();
}
