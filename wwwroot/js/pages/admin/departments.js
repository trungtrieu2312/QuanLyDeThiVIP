const me = Layout.init({ title: 'Bộ môn', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let departments = [];
  let subjectCount = {}; // { departmentId: số môn đang hoạt động }
  let editingId = null; // null = thêm mới
  let headDept = null; // bộ môn đang gán Trưởng bộ môn

  const LOADING = `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const errorRow = (msg) =>
    `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  // ---------- Nạp dữ liệu ----------
  async function load() {
    $('rows').innerHTML = LOADING;
    try {
      const [depts, subjects] = await Promise.all([
        API.get('/api/departments'),
        API.get('/api/subjects' + qs({ onlyActive: true }))
      ]);
      departments = depts;
      subjectCount = {};
      subjects.forEach((s) => {
        subjectCount[s.departmentId] = (subjectCount[s.departmentId] || 0) + 1;
      });
      render();
    } catch (err) {
      $('rows').innerHTML = errorRow(err.message);
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  function filtered() {
    const kw = $('kw').value.trim().toLowerCase();
    const st = $('f-status').value;
    return departments.filter(
      (d) =>
        (!kw || d.code.toLowerCase().includes(kw) || d.name.toLowerCase().includes(kw)) &&
        (!st || (st === 'active') === d.isActive)
    );
  }

  const pageRows = catalogue(
    ['code', 'name', 'headUserName', (d) => subjectCount[d.id] || 0, 'isActive'],
    render
  );
  function render() {
    const list = filtered();
    $('summary').textContent =
      list.length === departments.length
        ? `Tổng cộng ${departments.length} bộ môn`
        : `Hiển thị ${list.length} / ${departments.length} bộ môn`;

    if (list.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-diagram-3"></i>Không có bộ môn phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = pageRows(list).map(rowHtml).join('');
  }

  function rowHtml(d) {
    const head = d.headUserName
      ? `<i class="bi bi-person-check" style="color: var(--success)"></i> ${UI.esc(d.headUserName)}`
      : '<span class="badge badge-amber"><i class="bi bi-exclamation-triangle"></i>Chưa gán</span>';
    const status = d.isActive
      ? '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>'
      : '<span class="badge badge-gray"><i class="bi bi-eye-slash"></i>Đã ẩn</span>';

    return `
      <tr>
        <td><b>${UI.esc(d.code)}</b></td>
        <td>${UI.esc(d.name)}</td>
        <td>${head}</td>
        <td>${subjectCount[d.id] || 0}</td>
        <td>${status}</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${d.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="head" data-id="${d.id}" title="Gán Trưởng bộ môn"><i class="bi bi-person-badge"></i></button>
          <button class="btn-icon" data-act="active" data-id="${d.id}" title="${d.isActive ? 'Ẩn bộ môn' : 'Kích hoạt lại'}">
            <i class="bi bi-${d.isActive ? 'eye-slash' : 'eye'}"></i>
          </button>
        </td>
      </tr>`;
  }

  // ---------- Hộp thoại ----------
  const { openModal, closeModal } = UI;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      closeModal('dept-modal');
      closeModal('head-modal');
    }
  });

  // ---------- Thêm / Sửa ----------
  function openForm(dept) {
    editingId = dept ? dept.id : null;
    $('dm-title').textContent = dept ? 'Sửa bộ môn' : 'Thêm bộ môn';
    $('d-code').value = dept ? dept.code : '';
    $('d-name').value = dept ? dept.name : '';
    openModal('dept-modal');
    $('d-code').focus();
  }
  $('add-btn').addEventListener('click', () => openForm(null));

  $('dept-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const code = $('d-code').value.trim();
    const name = $('d-name').value.trim();
    if (!code) return UI.fieldError('d-code', 'Vui lòng nhập mã bộ môn');
    if (!name) return UI.fieldError('d-name', 'Vui lòng nhập tên bộ môn');

    const btn = $('dm-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      if (editingId) {
        await API.put(`/api/departments/${editingId}`, { code, name });
        UI.success('Đã cập nhật bộ môn');
      } else {
        await API.post('/api/departments', { code, name });
        UI.success('Đã thêm bộ môn');
      }
      closeModal('dept-modal');
      load();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Gán Trưởng bộ môn ----------
  async function openHead(dept) {
    headDept = dept;
    $('h-dept').textContent = dept.name;
    $('h-empty').classList.add('hidden');
    $('h-select').innerHTML = '<option value="">Đang tải...</option>';
    $('h-select').disabled = true;
    $('hm-submit').disabled = true;
    openModal('head-modal');

    try {
      const users = await API.get('/api/users' + qs({ role: 'TruongBoMon', departmentId: dept.id }));
      // Bỏ người bị khóa, trừ khi đó đang là Trưởng bộ môn hiện tại (để còn thấy mà gỡ)
      const list = users.filter((u) => !u.isLocked || u.id === dept.headUserId);

      $('h-select').innerHTML =
        '<option value="">-- Chưa gán --</option>' +
        list
          .map(
            (u) =>
              `<option value="${u.id}">${UI.esc(u.fullName)} (${UI.esc(u.email)})${u.isLocked ? ' - đã khóa' : ''}</option>`
          )
          .join('');
      $('h-select').value = dept.headUserId ? String(dept.headUserId) : '';
      $('h-empty').classList.toggle('hidden', list.length > 0);
      $('h-select').disabled = false;
      $('hm-submit').disabled = false;
    } catch (err) {
      closeModal('head-modal');
      UI.error(err.message);
    }
  }

  $('head-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const value = $('h-select').value;
    const userId = value ? Number(value) : null;

    const btn = $('hm-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      await API.put(`/api/departments/${headDept.id}/head`, { userId });
      UI.success(userId ? 'Đã gán Trưởng bộ môn' : 'Đã bỏ gán Trưởng bộ môn');
      closeModal('head-modal');
      load();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Ẩn / kích hoạt ----------
  async function toggleActive(dept) {
    const hiding = dept.isActive;
    const ok = await UI.confirm({
      title: hiding ? 'Ẩn bộ môn' : 'Kích hoạt bộ môn',
      message: hiding
        ? `Ẩn bộ môn "${dept.name}"? Bộ môn chỉ ẩn được khi không còn môn học nào đang hoạt động.`
        : `Kích hoạt lại bộ môn "${dept.name}"?`,
      confirmText: hiding ? 'Ẩn' : 'Kích hoạt',
      danger: hiding
    });
    if (!ok) return;

    try {
      await API.put(`/api/departments/${dept.id}/active`, { isActive: !hiding });
      UI.success(hiding ? 'Đã ẩn bộ môn' : 'Đã kích hoạt bộ môn');
      load();
    } catch (err) {
      UI.error(err.message);
    }
  }

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-act]');
    if (!btn) return;
    const dept = departments.find((d) => d.id === Number(btn.dataset.id));
    if (!dept) return;

    if (btn.dataset.act === 'edit') openForm(dept);
    else if (btn.dataset.act === 'head') openHead(dept);
    else if (btn.dataset.act === 'active') toggleActive(dept);
  });

  $('kw').addEventListener('input', UI.debounce(render, 200));
  $('f-status').addEventListener('change', render);

  load();
}
