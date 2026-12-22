const me = Layout.init({ title: 'Nhật ký hoạt động', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 20;
  let page = 1;
  tableControls(
    [],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      load();
    },
    PAGE_SIZE
  );
  let requestNo = 0;

  const LOADING = `<tr><td colspan="5"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const errorRow = (msg) =>
    `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function loadLookups() {
    const [users, actions] = await Promise.all([API.get('/api/users'), API.get('/api/admin/logs/actions')]);
    $('f-user').innerHTML =
      '<option value="">Tất cả người dùng</option>' +
      users
        .map(
          (u) =>
            `<option value="${u.id}">${UI.esc(u.fullName)} (${UI.esc(ROLE_LABEL[u.role] || u.role)})</option>`
        )
        .join('');
    // Chỉ liệt kê những hành động đã từng xảy ra
    $('f-action').innerHTML =
      '<option value="">Tất cả hành động</option>' +
      actions
        .map((a) => `<option value="${UI.esc(a)}">${UI.esc(Labels.text(Labels.LOG_ACTION, a))}</option>`)
        .join('');
  }

  // ---------- Nạp nhật ký ----------
  async function load() {
    const from = $('f-from').value;
    const to = $('f-to').value;
    if (from && to && from > to) return UI.error('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');

    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/admin/logs' +
          qs({
            keyword: $('kw').value.trim(),
            action: $('f-action').value,
            userId: $('f-user').value,
            from,
            to,
            page,
            pageSize: PAGE_SIZE
          })
      );
      if (no !== requestNo) return;
      render(data);
    } catch (err) {
      if (no !== requestNo) return;
      $('rows').innerHTML = errorRow(err.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function render(data) {
    const filtering =
      $('kw').value.trim() ||
      $('f-action').value ||
      $('f-user').value ||
      $('f-from').value ||
      $('f-to').value;
    $('summary').textContent = filtering
      ? `Tìm thấy ${data.total} bản ghi`
      : `Tổng cộng ${data.total} bản ghi`;

    if (data.items.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-journal-text"></i>Không có bản ghi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    $('rows').innerHTML = data.items
      .map(
        (l) => `
      <tr>
        <td style="white-space: nowrap">${UI.fmtDateTime(l.createdAt)}</td>
        <td>${l.userName ? UI.esc(l.userName) : '<span class="text-muted">Không xác định</span>'}</td>
        <td>${Labels.badge(Labels.LOG_ACTION, l.action)}</td>
        <td style="max-width: 420px">${l.detail ? UI.esc(l.detail) : '<span class="text-muted">—</span>'}</td>
        <td class="text-muted">${l.ipAddress ? UI.esc(l.ipAddress) : '—'}</td>
      </tr>`
      )
      .join('');

    Pager.render($('pager'), { page: data.page, pageSize: data.pageSize, total: data.total }, (p) => {
      page = p;
      load();
    });
  }

  // ---------- Lọc ----------
  const refilter = () => {
    page = 1;
    load();
  };
  $('kw').addEventListener('input', UI.debounce(refilter, 300));
  ['f-action', 'f-user', 'f-from', 'f-to'].forEach((id) => $(id).addEventListener('change', refilter));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-action', 'f-user', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    refilter();
  });
  $('refresh').addEventListener('click', () => {
    loadLookups().then(load);
  });

  loadLookups()
    .then(load)
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML = errorRow(err.message);
    });
}
