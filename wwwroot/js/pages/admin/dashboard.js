const me = Layout.init({ title: 'Tổng quan', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);

  // Màu cột theo trạng thái đề
  const STATUS_COLOR = {
    Draft: '#94a3b8',
    Pending: '#f59e0b',
    NeedsRevision: '#ef4444',
    Approved: '#22c55e',
    ReadyToPrint: '#3b82f6',
    Printed: '#8b5cf6'
  };

  // Các ô số liệu: key lấy từ GET /api/admin/stats
  const CARDS = [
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

  function renderCards(s) {
    $('stats').innerHTML = CARDS.map((c) => {
      const inner = `
        <div class="stat-icon ${c.cls}"><i class="bi bi-${c.icon}"></i></div>
        <div><div class="stat-num">${Number(s[c.key] || 0).toLocaleString('vi-VN')}</div><div class="stat-label">${c.label}</div></div>`;
      return c.href
        ? `<a class="card stat-card" href="${c.href}">${inner}</a>`
        : `<div class="card stat-card">${inner}</div>`;
    }).join('');
  }

  // Vẽ biểu đồ cột ngang: items = [{ label, count, color? }]
  function renderBars(el, items, defaultColor) {
    if (!items.length || items.every((i) => i.count === 0)) {
      el.innerHTML =
        '<div class="empty" style="padding: 24px 0"><i class="bi bi-bar-chart"></i>Chưa có dữ liệu</div>';
      return;
    }
    const max = Math.max(...items.map((i) => i.count));
    el.innerHTML = items
      .map(
        (i) => `
      <div class="bar-row">
        <div class="bar-label" title="${UI.esc(i.label)}">${UI.esc(i.label)}</div>
        <div class="bar-track"><div class="bar-fill" style="width: ${(i.count / max) * 100}%; background: ${i.color || defaultColor}"></div></div>
        <div class="bar-count">${i.count}</div>
      </div>`
      )
      .join('');
  }

  let exams = [],
    periods = [],
    dept = new Map();
  const year = $('school-year'),
    period = $('period');
  function options() {
    const matches = periods.filter((p) => !year.value || p.academicYear === year.value);
    period.replaceChildren(new Option('Tất cả đợt thi', ''), ...matches.map((p) => new Option(p.name, p.id)));
  }
  function countBy(rows, key) {
    const counts = new Map();
    for (const row of rows) {
      const name = key(row) || 'Chưa xác định';
      counts.set(name, (counts.get(name) || 0) + 1);
    }
    return Array.from(counts, ([label, count]) => ({ label, count })).sort((a, b) => b.count - a.count);
  }
  function plot() {
    const ids = new Set(periods.filter((p) => p.academicYear === year.value).map((p) => p.id));
    const rows = exams.filter(
      (x) =>
        (!year.value || ids.has(x.examPeriodId)) && (!period.value || String(x.examPeriodId) === period.value)
    );
    const parts = countBy(rows, (x) => x.status);
    let pos = 0;
    const gradient = parts.map(({ label, count }) => {
      const start = pos;
      pos += (100 * count) / rows.length;
      return `${STATUS_COLOR[label] || '#94a3b8'} ${start}% ${pos}%`;
    });
    $('c-status').innerHTML =
      `<div class="ring-wrap"><div class="ring" style="background:conic-gradient(${gradient.join(',') || '#dae7f3,#dae7f3'})"><b>${rows.length}<small>đề thi</small></b></div>
    <div>${parts.map(({ label, count }) => `<div class="legend"><i style="background:${STATUS_COLOR[label] || '#94a3b8'}"></i>${UI.esc(UI.STATUS[label]?.text || label)} <b>${count}</b></div>`).join('') || 'Chưa có đề'}</div></div>`;
    renderBars(
      $('c-dept'),
      countBy(rows, (x) => dept.get(x.departmentId)),
      '#116fe3'
    );
    renderBars($('c-subject'), countBy(rows, (x) => x.subjectName).slice(0, 5), '#0d9488');
    renderBars($('c-teacher'), countBy(rows, (x) => x.creatorName).slice(0, 5), '#755ed4');
    drawTrend(rows);
  }
  function drawTrend(rows) {
    const hist = new Map();
    for (const r of rows) {
      const d = UI.toDate(r.createdAt);
      if (!d) continue;
      const month = d.getFullYear() * 12 + d.getMonth();
      hist.set(month, (hist.get(month) || 0) + 1);
    }
    const out = $('trend');
    $('delta').textContent = '';
    if (!hist.size) {
      out.innerHTML = '<div class="empty">Chưa có dữ liệu theo tháng.</div>';
      return;
    }
    const now = new Date();
    const end =
      year.value || period.value ? Math.max(...hist.keys()) : now.getFullYear() * 12 + now.getMonth();
    const pts = Array.from({ length: 12 }, (_, i) => {
      const month = end - 11 + i;
      return {
        n: hist.get(month) || 0,
        label: `${UI.pad((month % 12) + 1)}/${String(Math.floor(month / 12)).slice(-2)}`
      };
    });
    const peak = Math.max(1, ...pts.map((p) => p.n));
    const delta = pts[11].n - pts[10].n;
    $('delta').textContent = `${pts[11].label} so với ${pts[10].label}: ${delta > 0 ? '+' : ''}${delta} đề`;
    const line = pts.map((p, i) => `${i * 67 + 35},${155 - (120 * p.n) / peak}`).join(' ');
    out.innerHTML = `<svg viewBox="0 0 807 192" role="img" aria-label="Số đề trong 12 tháng"><defs><linearGradient id="fill" x2="0" y2="1"><stop stop-color="#208cf7" stop-opacity=".28"/><stop offset="1" stop-color="#208cf7" stop-opacity=".03"/></linearGradient></defs>
    ${[35, 75, 115, 155].map((y) => `<path d="M35 ${y}h737" stroke="var(--border)" stroke-dasharray="4 4"/>`).join('')}
    <polygon points="35,155 ${line} 772,155" fill="url(#fill)"/><polyline points="${line}" fill="none" stroke="#1881f2" stroke-width="3" stroke-linejoin="round"/>
    ${pts.map((p, i) => `<g transform="translate(${35 + 67 * i} 0)" fill="currentColor" text-anchor="middle" font-size="12"><circle cy="${155 - (120 * p.n) / peak}" r="4" fill="#fff" stroke="#0876eb" stroke-width="3"/><text y="${141 - (120 * p.n) / peak}">${p.n}</text><text y="180">${p.label}</text></g>`).join('')}</svg>`;
    out.scrollLeft = out.scrollWidth;
  }
  async function load() {
    $('refresh').disabled = true;
    $('sub').textContent = 'Đang tải…';
    try {
      const [stats, items, terms, departments, history] = await Promise.all(
        [
          '/api/admin/stats',
          '/api/admin/exams',
          '/api/exam-periods',
          '/api/departments',
          '/api/admin/history?page=1&pageSize=5'
        ].map((url) => API.get(url))
      );
      renderCards(stats);
      renderBars(
        $('c-role'),
        (stats.usersByRole || []).map((x) => ({ label: ROLE_LABEL[x.name] || x.name, count: x.count })),
        '#087ed7'
      );
      exams = items;
      periods = terms;
      dept = new Map(departments.map((d) => [d.id, d.name]));
      const oldYear = year.value,
        oldPeriod = period.value;
      year.replaceChildren(
        new Option('Tất cả năm học', ''),
        ...[...new Set(periods.map((x) => x.academicYear))]
          .sort()
          .reverse()
          .map((y) => new Option(y, y))
      );
      year.value = oldYear;
      if (year.selectedIndex < 0) year.selectedIndex = 0;
      options();
      period.value = oldPeriod;
      if (period.selectedIndex < 0) period.selectedIndex = 0;
      plot();
      $('recent').innerHTML =
        (history.items || [])
          .map(
            (x) =>
              `<a href="/admin/exams.html?open=${x.examId}"><div><b>${UI.esc(x.examCode)} · ${UI.esc(x.performerName)}</b><small>${UI.fmtDateTime(x.createdAt)}</small></div>${Labels.badge(Labels.HISTORY_ACTION, x.action)}</a>`
          )
          .join('') || 'Chưa có hoạt động';
      $('sub').textContent = 'Cập nhật lúc ' + UI.fmtDateTime(new Date());
    } catch (err) {
      $('sub').textContent = 'Không tải được thống kê';
      $('stats').replaceChildren();
      UI.error(err.message);
    } finally {
      $('refresh').disabled = false;
    }
  }
  year.onchange = () => {
    options();
    plot();
  };
  period.onchange = plot;
  $('refresh').onclick = load;
  load();
}
