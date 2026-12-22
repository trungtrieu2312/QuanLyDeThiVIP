const me = Layout.init({ title: 'Môn học', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let subjects = [];
  let departments = [];
  let editingId = null;
  let requestNo = 0;

  const LOADING = `<tr><td colspan="5"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // ---------- Nạp danh sách bộ môn cho các ô chọn ----------
  async function loadDepartments() {
    departments = await API.get('/api/departments');
    const options = departments
      .map((d) => `<option value="${d.id}">${UI.esc(d.name)}${d.isActive ? '' : ' (đã ẩn)'}</option>`)
      .join('');
    $('f-dept').innerHTML = '<option value="">Tất cả bộ môn</option>' + options;
  }

  // Ô chọn bộ môn trong form: chỉ bộ môn đang hoạt động, riêng khi sửa thì giữ cả bộ môn hiện tại
  function fillFormDepartments(currentId) {
    const list = departments.filter((d) => d.isActive || d.id === currentId);
    $('s-dept').innerHTML =
      '<option value="">-- Chọn bộ môn --</option>' +
      list
        .map((d) => `<option value="${d.id}">${UI.esc(d.name)}${d.isActive ? '' : ' (đã ẩn)'}</option>`)
        .join('');
  }

  // ---------- Nạp môn học (tìm kiếm và lọc bộ môn do server làm, lọc trạng thái làm ở trình duyệt) ----------
  async function load() {
    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/subjects' +
          qs({
            keyword: $('kw').value.trim(),
            departmentId: $('f-dept').value
          })
      );
      if (no !== requestNo) return;
      subjects = data;
      render();
    } catch (err) {
      if (no !== requestNo) return;
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const pageRows = catalogue(['code', 'name', 'departmentName', 'isActive'], render);
  function render() {
    const st = $('f-status').value;
    const list = subjects.filter((s) => !st || (st === 'active') === s.isActive);
    const filtering = $('kw').value.trim() || $('f-dept').value || st;

    $('summary').textContent = filtering
      ? `Tìm thấy ${list.length} môn học`
      : `Tổng cộng ${list.length} môn học`;

    if (list.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-book"></i>Không có môn học phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = pageRows(list)
      .map(
        (s) => `
      <tr>
        <td><b>${UI.esc(s.code)}</b></td>
        <td>${UI.esc(s.name)}</td>
        <td>${UI.esc(s.departmentName)}</td>
        <td>${
          s.isActive
            ? '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>'
            : '<span class="badge badge-gray"><i class="bi bi-eye-slash"></i>Đã ẩn</span>'
        }</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${s.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="active" data-id="${s.id}" title="${s.isActive ? 'Ẩn môn học' : 'Kích hoạt lại'}">
            <i class="bi bi-${s.isActive ? 'eye-slash' : 'eye'}"></i>
          </button>
        </td>
      </tr>`
      )
      .join('');
  }

  // ---------- Hộp thoại ----------
  const { openModal, closeModal } = UI;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') closeModal('subject-modal');
  });

  function openForm(subject) {
    editingId = subject ? subject.id : null;
    $('sm-title').textContent = subject ? 'Sửa môn học' : 'Thêm môn học';
    fillFormDepartments(subject ? subject.departmentId : null);
    $('s-code').value = subject ? subject.code : '';
    $('s-name').value = subject ? subject.name : '';
    $('s-dept').value = subject ? String(subject.departmentId) : '';
    openModal('subject-modal');
    $('s-code').focus();
  }
  $('add-btn').addEventListener('click', () => openForm(null));

  $('subject-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const code = $('s-code').value.trim();
    const name = $('s-name').value.trim();
    const departmentId = $('s-dept').value ? Number($('s-dept').value) : null;

    if (!code) return UI.fieldError('s-code', 'Vui lòng nhập mã môn học');
    if (!name) return UI.fieldError('s-name', 'Vui lòng nhập tên môn học');
    if (!departmentId) return UI.fieldError('s-dept', 'Vui lòng chọn bộ môn');

    const btn = $('sm-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      if (editingId) {
        await API.put(`/api/subjects/${editingId}`, { code, name, departmentId });
        UI.success('Đã cập nhật môn học');
      } else {
        await API.post('/api/subjects', { code, name, departmentId });
        UI.success('Đã thêm môn học');
      }
      closeModal('subject-modal');
      load();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Ẩn / kích hoạt ----------
  async function toggleActive(subject) {
    const hiding = subject.isActive;
    const ok = await UI.confirm({
      title: hiding ? 'Ẩn môn học' : 'Kích hoạt môn học',
      message: hiding
        ? `Ẩn môn học "${subject.name}"? Giáo viên sẽ không chọn được môn này khi soạn đề mới. Các đề đã có không bị ảnh hưởng.`
        : `Kích hoạt lại môn học "${subject.name}"?`,
      confirmText: hiding ? 'Ẩn' : 'Kích hoạt',
      danger: hiding
    });
    if (!ok) return;

    try {
      await API.put(`/api/subjects/${subject.id}/active`, { isActive: !hiding });
      UI.success(hiding ? 'Đã ẩn môn học' : 'Đã kích hoạt môn học');
      load();
    } catch (err) {
      UI.error(err.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-act]');
    if (!btn) return;
    const subject = subjects.find((s) => s.id === Number(btn.dataset.id));
    if (!subject) return;
    if (btn.dataset.act === 'edit') openForm(subject);
    else if (btn.dataset.act === 'active') toggleActive(subject);
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', UI.debounce(load, 300));
  $('f-dept').addEventListener('change', load);
  $('f-status').addEventListener('change', render); // lọc trạng thái không cần gọi lại server
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    $('f-dept').value = '';
    $('f-status').value = '';
    load();
  });

  loadDepartments()
    .then(load)
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML =
        `<tr><td colspan="5"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
    });
}
