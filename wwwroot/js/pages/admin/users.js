const me = Layout.init({ title: 'Người dùng', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  const NEEDS_DEPT = ['GiaoVien', 'TruongBoMon']; // 2 vai trò bắt buộc thuộc bộ môn
  const ROLE_BADGE = { Admin: 'purple', GiaoVien: 'blue', TruongBoMon: 'amber', KhaoThi: 'green' };

  let users = [];
  let roles = [];
  let departments = [];
  let editingId = null; // null = đang thêm mới
  let resetId = null;
  let requestNo = 0; // chống kết quả cũ ghi đè kết quả mới khi gõ tìm kiếm nhanh

  const roleText = (name) => ROLE_LABEL[name] || name;
  const deptName = (id) => (departments.find((d) => d.id === id) || {}).name || '—';

  // ---------- Nạp danh mục cho các ô chọn ----------
  async function loadLookups() {
    [roles, departments] = await Promise.all([API.get('/api/users/roles'), API.get('/api/departments')]);

    const roleOptions = roles
      .map((r) => `<option value="${UI.esc(r.name)}">${UI.esc(roleText(r.name))}</option>`)
      .join('');
    $('f-role').innerHTML = '<option value="">Tất cả vai trò</option>' + roleOptions;
    $('u-role').innerHTML = '<option value="">-- Chọn vai trò --</option>' + roleOptions;

    const deptLabel = (d) => d.name + (d.isActive ? '' : ' (đã ẩn)');
    const deptOptions = departments
      .map((d) => `<option value="${d.id}">${UI.esc(deptLabel(d))}</option>`)
      .join('');
    $('f-dept').innerHTML = '<option value="">Tất cả bộ môn</option>' + deptOptions;
    $('u-dept').innerHTML = '<option value="">-- Chọn bộ môn --</option>' + deptOptions;
  }

  // ---------- Nạp danh sách người dùng ----------
  async function loadUsers() {
    const no = ++requestNo;
    $('rows').innerHTML =
      `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
    try {
      const data = await API.get(
        '/api/users' +
          qs({
            keyword: $('kw').value.trim(),
            role: $('f-role').value,
            departmentId: $('f-dept').value
          })
      );
      if (no !== requestNo) return; // đã có lần tải mới hơn, bỏ kết quả này
      users = data;
      render();
    } catch (err) {
      if (no !== requestNo) return;
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const pageRows = catalogue(
    ['fullName', (u) => roleText(u.role), (u) => deptName(u.departmentId), 'isLocked', 'lastLoginAt'],
    render
  );
  function render() {
    const filtering = $('kw').value.trim() || $('f-role').value || $('f-dept').value;
    $('summary').textContent = filtering
      ? `Tìm thấy ${users.length} người dùng`
      : `Tổng cộng ${users.length} người dùng`;

    if (users.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-people"></i>Không có người dùng phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = pageRows(users).map(rowHtml).join('');
  }

  function rowHtml(u) {
    const self = u.id === me.id;
    const dim = 'style="opacity: .35; cursor: not-allowed"';

    const status = u.isLocked
      ? '<span class="badge badge-red"><i class="bi bi-lock-fill"></i>Đã khóa</span>'
      : '<span class="badge badge-green"><i class="bi bi-check-circle"></i>Hoạt động</span>';
    const mustChange = u.mustChangePassword
      ? '<span class="badge badge-amber"><i class="bi bi-key"></i>Chờ đổi mật khẩu</span>'
      : '';

    return `
      <tr>
        <td>
          <span class="person-mark">${UI.esc(u.fullName.trim().split(/\s+/).at(-1).slice(0, 1).toUpperCase())}</span><div><b>${UI.esc(u.fullName)}</b> ${self ? '<span class="badge badge-gray">Bạn</span>' : ''}</div>
          <div class="text-muted" style="font-size: 13px">${UI.esc(u.email)}</div>
        </td>
        <td><span class="badge badge-${ROLE_BADGE[u.role] || 'gray'}">${UI.esc(roleText(u.role))}</span></td>
        <td>${u.departmentId ? UI.esc(deptName(u.departmentId)) : '<span class="text-muted">—</span>'}</td>
        <td><div class="flex wrap gap-8">${status}${mustChange}</div></td>
        <td>${u.lastLoginAt ? UI.fmtDateTime(u.lastLoginAt) : '<span class="text-muted">Chưa đăng nhập</span>'}</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${u.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="reset" data-id="${u.id}" title="Đặt lại mật khẩu"><i class="bi bi-key"></i></button>
          <button class="btn-icon" data-act="lock" data-id="${u.id}"
                  title="${self ? 'Không thể tự khóa chính mình' : u.isLocked ? 'Mở khóa' : 'Khóa tài khoản'}"
                  ${self ? 'disabled ' + dim : ''}>
            <i class="bi bi-${u.isLocked ? 'unlock' : 'lock'}"></i>
          </button>
        </td>
      </tr>`;
  }

  // ---------- Hộp thoại ----------
  const { openModal, closeModal } = UI;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') {
      closeModal('user-modal');
      closeModal('reset-modal');
    }
  });

  // Chỉ hiện ô Bộ môn khi vai trò cần bộ môn
  function syncDeptVisibility() {
    const need = NEEDS_DEPT.includes($('u-role').value);
    $('u-dept-group').classList.toggle('hidden', !need);
    if (!need) $('u-dept').value = '';
  }
  $('u-role').addEventListener('change', syncDeptVisibility);

  function openUserForm(user) {
    editingId = user ? user.id : null;
    const self = user && user.id === me.id;

    $('um-title').textContent = user ? 'Sửa người dùng' : 'Thêm người dùng';
    $('um-icon').className = 'bi bi-' + (user ? 'pencil-square' : 'person-plus');

    $('u-name').value = user ? user.fullName : '';
    $('u-email').value = user ? user.email : '';
    $('u-email').disabled = !!user; // API không cho đổi email
    $('u-email-hint').classList.toggle('hidden', !!user);
    $('u-pass').value = '';
    $('u-pass-group').classList.toggle('hidden', !!user); // chỉ nhập mật khẩu khi tạo mới

    $('u-role').value = user ? user.role : '';
    $('u-role').disabled = !!self; // không tự đổi vai trò của mình
    $('u-role-hint').classList.toggle('hidden', !self);
    $('u-dept').value = user && user.departmentId ? String(user.departmentId) : '';
    syncDeptVisibility();

    openModal('user-modal');
    $('u-name').focus();
  }

  $('add-btn').addEventListener('click', () => openUserForm(null));

  $('user-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const fullName = $('u-name').value.trim();
    const email = $('u-email').value.trim();
    const password = $('u-pass').value;
    const role = $('u-role').value;
    const needDept = NEEDS_DEPT.includes(role);
    const departmentId = needDept && $('u-dept').value ? Number($('u-dept').value) : null;

    if (!fullName) return UI.fieldError('u-name', 'Vui lòng nhập họ và tên');
    if (!editingId) {
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) return UI.fieldError('u-email', 'Email không hợp lệ');
      if (password.length < 6) return UI.fieldError('u-pass', 'Mật khẩu tối thiểu 6 ký tự');
    }
    if (!role) return UI.fieldError('u-role', 'Vui lòng chọn vai trò');
    if (needDept && !departmentId)
      return UI.fieldError('u-dept', 'Giáo viên và Trưởng bộ môn phải thuộc một bộ môn');

    const btn = $('um-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      if (editingId) {
        await API.put(`/api/users/${editingId}`, { fullName, role, departmentId });
        UI.success('Đã cập nhật người dùng');
      } else {
        await API.post('/api/users', { fullName, email, password, role, departmentId });
        UI.success('Đã thêm người dùng');
      }
      closeModal('user-modal');
      loadUsers();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Đặt lại mật khẩu ----------
  function openReset(user) {
    resetId = user.id;
    $('reset-name').textContent = user.fullName;
    $('r-pass').value = '';
    openModal('reset-modal');
    $('r-pass').focus();
  }

  $('reset-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const newPassword = $('r-pass').value;
    if (newPassword.length < 6) return UI.fieldError('r-pass', 'Mật khẩu tối thiểu 6 ký tự');

    const btn = $('rm-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      await API.put(`/api/users/${resetId}/reset-password`, { newPassword });
      UI.success('Đã đặt lại mật khẩu');
      closeModal('reset-modal');
      loadUsers();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Khóa / mở khóa ----------
  async function toggleLock(user) {
    const locking = !user.isLocked;
    const ok = await UI.confirm({
      title: locking ? 'Khóa tài khoản' : 'Mở khóa tài khoản',
      message: locking
        ? `Khóa tài khoản của ${user.fullName}? Người này sẽ không đăng nhập được nữa.`
        : `Mở khóa tài khoản của ${user.fullName}?`,
      confirmText: locking ? 'Khóa' : 'Mở khóa',
      danger: locking
    });
    if (!ok) return;

    try {
      await API.put(`/api/users/${user.id}/lock`, { isLocked: locking });
      UI.success(locking ? 'Đã khóa tài khoản' : 'Đã mở khóa tài khoản');
      loadUsers();
    } catch (err) {
      UI.error(err.message);
    }
  }

  // ---------- Bấm nút trong bảng (gom một chỗ cho mọi dòng) ----------
  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-act]');
    if (!btn || btn.disabled) return;
    const user = users.find((u) => u.id === Number(btn.dataset.id));
    if (!user) return;

    if (btn.dataset.act === 'edit') openUserForm(user);
    else if (btn.dataset.act === 'reset') openReset(user);
    else if (btn.dataset.act === 'lock') toggleLock(user);
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', UI.debounce(loadUsers, 300));
  $('f-role').addEventListener('change', loadUsers);
  $('f-dept').addEventListener('change', loadUsers);
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    $('f-role').value = '';
    $('f-dept').value = '';
    loadUsers();
  });

  // ---------- Chạy lần đầu ----------
  loadLookups()
    .then(loadUsers)
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
    });
}
