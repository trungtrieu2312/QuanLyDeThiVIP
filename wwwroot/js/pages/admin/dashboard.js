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
    { key: 'lockedUsers', icon: 'lock', cls: 'red', label: 'Tài khoản bị khóa', href: '/admin/users.html' },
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
    { key: 'totalCopies', icon: 'stack', cls: 'blue', label: 'Tổng số bản đã in', href: null }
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

  async function load() {
    $('sub').textContent = 'Đang tải...';
    try {
      const s = await API.get('/api/admin/stats');
      renderCards(s);

      renderBars(
        $('c-status'),
        s.examsByStatus.map((x) => ({
          label: (UI.STATUS[x.name] || { text: x.name }).text,
          count: x.count,
          color: STATUS_COLOR[x.name]
        })),
        '#2563eb'
      );

      renderBars(
        $('c-dept'),
        s.examsByDepartment.map((x) => ({ label: x.name, count: x.count })),
        '#2563eb'
      );
      renderBars(
        $('c-subject'),
        s.examsBySubject.map((x) => ({ label: x.name, count: x.count })),
        '#0d9488'
      );
      renderBars(
        $('c-teacher'),
        s.examsByTeacher.map((x) => ({ label: x.name, count: x.count })),
        '#7c3aed'
      );
      renderBars(
        $('c-role'),
        s.usersByRole.map((x) => ({ label: ROLE_LABEL[x.name] || x.name, count: x.count })),
        '#d97706'
      );

      $('sub').textContent = 'Cập nhật lúc ' + UI.fmtDateTime(new Date().toISOString());
    } catch (err) {
      $('sub').textContent = 'Không tải được dữ liệu';
      UI.error(err.message);
    }
  }

  $('refresh').addEventListener('click', load);
  load();
}
