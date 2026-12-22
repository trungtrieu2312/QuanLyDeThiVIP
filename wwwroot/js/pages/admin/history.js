const me = Layout.init({ title: 'Lịch sử xử lý', roles: ['Admin'] });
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

  const LOADING = `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const errorRow = (msg) =>
    `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function loadLookups() {
    const users = await API.get('/api/users');
    $('f-action').innerHTML =
      '<option value="">Tất cả hành động</option>' +
      Object.entries(Labels.HISTORY_ACTION)
        .map(([k, v]) => `<option value="${k}">${UI.esc(v.text)}</option>`)
        .join('');
    $('f-status').innerHTML =
      '<option value="">Tất cả trạng thái đích</option>' +
      Object.entries(UI.STATUS)
        .map(([k, v]) => `<option value="${k}">${UI.esc(v.text)}</option>`)
        .join('');
    $('f-user').innerHTML =
      '<option value="">Tất cả người thực hiện</option>' +
      users
        .map(
          (u) =>
            `<option value="${u.id}">${UI.esc(u.fullName)} (${UI.esc(ROLE_LABEL[u.role] || u.role)})</option>`
        )
        .join('');
  }

  // ---------- Nạp lịch sử (lọc và phân trang do server làm) ----------
  async function load() {
    const from = $('f-from').value;
    const to = $('f-to').value;
    if (from && to && from > to) return UI.error('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc');

    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/admin/history' +
          qs({
            action: $('f-action').value,
            status: $('f-status').value,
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
      $('f-action').value || $('f-status').value || $('f-user').value || $('f-from').value || $('f-to').value;
    $('summary').textContent = filtering
      ? `Tìm thấy ${data.total} bản ghi`
      : `Tổng cộng ${data.total} bản ghi`;

    if (data.items.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-clock-history"></i>Không có bản ghi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    $('rows').innerHTML = data.items
      .map((h) => {
        const change =
          h.fromStatus && h.fromStatus !== h.toStatus
            ? `<div class="flex items-center wrap gap-8">${UI.statusBadge(h.fromStatus)} <i class="bi bi-arrow-right"></i> ${UI.statusBadge(h.toStatus)}</div>`
            : UI.statusBadge(h.toStatus);
        return `
        <tr>
          <td style="white-space: nowrap">${UI.fmtDateTime(h.createdAt)}</td>
          <td>
            <a href="/admin/exams.html?open=${h.examId}"><b>${UI.esc(h.examCode)}</b></a>
            <div class="text-muted" style="font-size: 13px">${UI.esc(h.examTitle)}</div>
          </td>
          <td>${Labels.badge(Labels.HISTORY_ACTION, h.action)}</td>
          <td>${change}</td>
          <td>${UI.esc(h.performerName)}</td>
          <td style="max-width: 320px; white-space: pre-wrap">${h.comment ? UI.esc(h.comment) : '<span class="text-muted">—</span>'}</td>
        </tr>`;
      })
      .join('');

    Pager.render($('pager'), { page: data.page, pageSize: data.pageSize, total: data.total }, (p) => {
      page = p;
      load();
    });
  }

  // ---------- Lọc: mỗi lần đổi bộ lọc thì quay về trang 1 ----------
  const refilter = () => {
    page = 1;
    load();
  };
  ['f-action', 'f-status', 'f-user', 'f-from', 'f-to'].forEach((id) =>
    $(id).addEventListener('change', refilter)
  );
  $('clear-filter').addEventListener('click', () => {
    ['f-action', 'f-status', 'f-user', 'f-from', 'f-to'].forEach((id) => {
      $(id).value = '';
    });
    refilter();
  });

  loadLookups()
    .then(load)
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML = errorRow(err.message);
    });
}
