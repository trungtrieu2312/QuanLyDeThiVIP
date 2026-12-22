import { activity, pages } from '../activity.js';
const user = Layout.init({ title: 'Trang chủ' });
if (user) start(user);

async function start({ role, fullName }) {
  const $ = (id) => document.getElementById(id);
  $('hello').textContent = 'Xin chào, ' + fullName;
  $('role').textContent = ROLE_LABEL[role] || role;
  const menu = Layout.menuFor(role).filter((x) => x.ready);
  const statuses = {
    GiaoVien: ['Draft', 'NeedsRevision', 'Pending', 'Approved'],
    TruongBoMon: ['Pending', 'NeedsRevision', 'Approved', 'Printed'],
    KhaoThi: ['Approved', 'ReadyToPrint', 'Printed']
  };
  const focus = {
    GiaoVien: ['NeedsRevision', 'Draft'],
    TruongBoMon: ['Pending'],
    KhaoThi: ['Approved', 'ReadyToPrint']
  };
  const action = role === 'GiaoVien' ? menu.find((x) => x.href.endsWith('exam-edit.html')) : menu[0];
  $('sub').innerHTML =
    `<a class="btn" href="${action.href}"><i class="bi bi-${action.icon}"></i>${action.text}<i class="bi bi-arrow-right"></i></a>`;
  $('features').innerHTML = menu
    .map(
      (it) =>
        `<a class="card feature" href="${it.href}"><div class="feature-icon"><i class="bi bi-${it.icon}"></i></div><div><h3>${it.text}</h3><p>${it.desc}</p></div><i class="bi bi-arrow-up-right shortcut"></i></a>`
    )
    .join('');
  try {
    const [rows, stats, periods] = await Promise.all([
      activity(role),
      role === 'Admin' ? API.get('/api/admin/stats') : null,
      API.get('/api/exam-periods').catch(() => null)
    ]);
    const metrics = stats
      ? Object.entries({
          totalUsers: 'users',
          totalDepartments: 'departments',
          totalSubjects: 'subjects',
          totalExams: 'exams'
        }).map(([k, path]) => {
          const item = menu.find((x) => x.href === '/admin/' + path + '.html');
          return [item.text, stats[k], item.icon, item.href];
        })
      : statuses[role].map((s) => [
          UI.STATUS[s].text,
          rows.filter((x) => x.status === s).length,
          UI.STATUS[s].icon,
          pages[role] + '?status=' + s
        ]);
    const todo = rows
      .filter((x) => focus[role]?.includes(x.status))
      .sort((a, b) => focus[role].indexOf(a.status) - focus[role].indexOf(b.status));
    const recent = (todo.length ? todo : rows).slice(0, 5);
    const open = periods
      ?.filter((x) => !x.isClosed)
      .sort((a, b) => (a.endDate || 'z').localeCompare(b.endDate || 'z'))
      .slice(0, 4);
    $('work').innerHTML =
      `<div class="stat-grid">${metrics.map(([label, value, icon, href], i) => `<a class="stat-card card" href="${href}"><span class="stat-icon ${['blue', 'teal', 'purple', 'amber'][i]}"><i class="bi bi-${icon}"></i></span><div><div class="stat-label">${label}</div><div class="stat-num">${value ?? '—'}</div></div></a>`).join('')}</div>
 <div class="work-grid"><article class="card card-body"><div class="panel-title"><h3>${stats ? 'Hoạt động gần đây' : todo.length ? 'Đề cần xử lý' : 'Cập nhật gần đây'}</h3><a href="${stats ? '/admin/history.html' : pages[role]}">Xem tất cả <i class="bi bi-arrow-right"></i></a></div>
 <div class="feed">${recent.map((x) => `<a href="${x.href}"><div><b>${UI.esc(x.title)}</b><small>${UI.esc(x.person || x.subject)} · ${UI.fmtDateTime(x.date)}</small></div>${stats ? Labels.badge(Labels.HISTORY_ACTION, x.action) : UI.statusBadge(x.status)}</a>`).join('') || '<p class="empty">Chưa có đề thi.</p>'}</div></article>
 <article class="card card-body"><h3><i class="bi bi-calendar3"></i> Đợt thi đang mở</h3>${open?.map((p) => `<div class="period-line"><b>${UI.esc(p.name)}</b><small>${UI.esc(p.academicYear)} · ${UI.fmtDate(p.startDate)} – ${UI.fmtDate(p.endDate)}</small></div>`).join('') || `<p class="text-muted">${periods ? 'Chưa có đợt thi đang mở.' : 'Không tải được đợt thi.'}</p>`}</article></div>`;
  } catch (err) {
    $('work').textContent = 'Không tải được dữ liệu tổng hợp. ' + err.message;
  }
}
