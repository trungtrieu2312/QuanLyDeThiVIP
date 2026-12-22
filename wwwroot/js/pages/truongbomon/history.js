const me = Layout.init({ title: 'Lịch sử xử lý', roles: ['TruongBoMon'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 15;
  const COLS = 6;

  let all = [];
  let page = 1;
  const orderRows = tableControls(
    ['createdAt', 'examCode', 'subjectName', 'action', 'performerName', 'comment'],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      render();
    },
    PAGE_SIZE
  );

  const errorRow = (msg) =>
    `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  async function load() {
    $('rows').innerHTML =
      `<tr><td colspan="${COLS}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
    try {
      all = await API.get('/api/reviews/history');
      renderStats();
      page = 1;
      render();
    } catch (err) {
      $('rows').innerHTML = errorRow(err.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  // Ba ô số liệu: tính trên toàn bộ lịch sử, không phụ thuộc bộ lọc
  function renderStats() {
    const approved = all.filter((h) => h.action === 'Approve').length;
    const rejected = all.filter((h) => h.action === 'Reject').length;
    const cards = [
      { icon: 'clock-history', cls: 'blue', num: all.length, label: 'Lần xử lý' },
      { icon: 'check-circle', cls: 'green', num: approved, label: 'Lần duyệt' },
      { icon: 'arrow-return-left', cls: 'red', num: rejected, label: 'Lần yêu cầu chỉnh sửa' }
    ];
    $('stats').innerHTML = cards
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
  function filtered() {
    const kw = $('kw').value.trim().toLowerCase();
    const action = $('f-action').value;
    const from = $('f-from').value; // dạng 2026-11-01
    const to = $('f-to').value;

    return all.filter((h) => {
      const day = (h.createdAt || '').slice(0, 10);
      return (
        (!action || h.action === action) &&
        (!from || day >= from) &&
        (!to || day <= to) &&
        (!kw ||
          [h.examCode, h.examTitle, h.subjectName, h.performerName].some((x) =>
            (x || '').toLowerCase().includes(kw)
          ))
      );
    });
  }

  function render() {
    const list = filtered();
    const filtering = list.length !== all.length;
    $('summary').textContent = filtering
      ? `Tìm thấy ${list.length} / ${all.length} bản ghi`
      : `Tổng cộng ${all.length} bản ghi`;

    if (list.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-clock-history"></i>${all.length ? 'Không có bản ghi phù hợp' : 'Chưa có đề nào được duyệt hoặc trả về'}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const slice = orderRows(list).slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    $('rows').innerHTML = slice
      .map(
        (h) => `
      <tr>
        <td style="white-space: nowrap">${UI.fmtDateTime(h.createdAt)}</td>
        <td>
          <a href="/truongbomon/reviews.html?open=${h.examId}"><b>${UI.esc(h.examCode)}</b></a>
          <div class="text-muted" style="font-size: 13px">${UI.esc(h.examTitle)}</div>
        </td>
        <td>${UI.esc(h.subjectName)}</td>
        <td>${Labels.badge(Labels.HISTORY_ACTION, h.action)}</td>
        <td>${UI.esc(h.performerName)}</td>
        <td style="max-width: 320px; white-space: pre-wrap">${h.comment ? UI.esc(h.comment) : '<span class="text-muted">—</span>'}</td>
      </tr>`
      )
      .join('');

    Pager.render($('pager'), { page, pageSize: PAGE_SIZE, total: list.length }, (p) => {
      page = p;
      render();
    });
  }

  // ---------- Lọc: mỗi lần đổi bộ lọc quay về trang 1 ----------
  const refilter = () => {
    const from = $('f-from').value;
    const to = $('f-to').value;
    if (from && to && from > to) return UI.error('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');
    page = 1;
    render();
  };
  $('kw').addEventListener('input', UI.debounce(refilter, 200));
  ['f-action', 'f-from', 'f-to'].forEach((id) => $(id).addEventListener('change', refilter));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-action', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    page = 1;
    render();
  });
  $('refresh').addEventListener('click', load);

  load();
}
