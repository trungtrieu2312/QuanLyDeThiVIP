export const pages = {
  Admin: '/admin/exams.html',
  GiaoVien: '/giaovien/exams.html',
  TruongBoMon: '/truongbomon/reviews.html',
  KhaoThi: '/khaothi/printing.html'
};
const routes = {
  Admin: '/api/admin/history?page=1&pageSize=20',
  GiaoVien: '/api/exams',
  TruongBoMon: '/api/reviews',
  KhaoThi: '/api/printing'
};
let request;
export function activity(role, refresh = false) {
  if (!request || refresh)
    request = API.get(routes[role]).then((data) => {
      const rows = role === 'Admin' ? data.items : data;
      return (rows || [])
        .map((e) => ({
          key: role === 'Admin' ? String(e.id) : `${e.id}:${e.status}:${e.updatedAt}`,
          title: e.examTitle || e.title,
          code: e.examCode || e.code,
          action: e.action,
          status: role === 'Admin' ? e.toStatus : e.status,
          person: role === 'Admin' ? e.performerName : e.creatorName,
          subject: e.subjectName,
          date: e.updatedAt || e.createdAt,
          href: `${pages[role]}?open=${Number(e.examId || e.id)}`
        }))
        .sort((a, b) => new Date(b.date) - new Date(a.date));
    });
  return request;
}
export function initBell(user) {
  const bell = document.getElementById('bell');
  const key = `seen:${user.role}:${user.id}`;
  const dialog = document.createElement('dialog');
  dialog.className = 'panel-dialog';
  dialog.setAttribute('aria-label', 'Thông báo');
  dialog.innerHTML =
    '<div class="panel-title"><h2>Thông báo</h2><button class="btn-icon" aria-label="Đóng"><i class="bi bi-x-lg"></i></button></div><div class="feed"></div><button class="btn btn-secondary btn-block">Đánh dấu đã đọc</button>';
  document.body.append(dialog);
  const list = dialog.querySelector('.feed');
  const mark = dialog.lastElementChild;
  const seen = new Set(JSON.parse(localStorage.getItem(key) || '[]'));
  let latest = [];
  const showCount = (n) => {
    bell.dataset.count = n || '';
    bell.title = n ? `${n} thông báo chưa đọc` : 'Thông báo';
  };
  const paint = () => {
    const n = latest.filter((x) => !seen.has(x.key)).length;
    sessionStorage.setItem(key, n);
    showCount(n);
    mark.disabled = !n;
    list.innerHTML =
      latest
        .map(
          (x, i) =>
            `<a href="${x.href}" data-index="${i}" class="${seen.has(x.key) ? '' : 'unread'}"><b>${UI.esc(x.title)}</b><small>${UI.esc(UI.STATUS[x.status]?.text || x.status)} · ${UI.fmtDateTime(x.date)}</small></a>`
        )
        .join('') || '<p class="empty">Chưa có thông báo.</p>';
  };
  function remember(items) {
    items.forEach((x) => seen.add(x.key));
    localStorage.setItem(key, JSON.stringify([...seen].slice(-200)));
  }
  list.onclick = (e) => {
    const a = e.target.closest('a');
    if (a) {
      remember([latest[a.dataset.index]]);
      sessionStorage.setItem(key, latest.filter((x) => !seen.has(x.key)).length);
    }
  };
  mark.onclick = () => {
    remember(latest);
    paint();
  };
  dialog.querySelector('button').onclick = () => dialog.close();
  async function load(refresh) {
    try {
      const data = await activity(user.role, refresh);
      latest = data.filter((x) => x.status !== 'Draft').slice(0, 20);
      paint();
    } catch {
      list.textContent = 'Không tải được thông báo. Mở lại để thử lại.';
      mark.disabled = true;
    }
  }
  bell.onclick = () => {
    dialog.showModal();
    load(true);
  };
  // Chỉ tải lại danh sách khi vào trang chủ hoặc mở chuông.
  if (location.pathname === '/home.html') load(false);
  else showCount(Number(sessionStorage.getItem(key)) || 0);
}
