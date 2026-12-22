const me = Layout.init({ title: 'Đợt thi', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let periods = [];
  let editingId = null;

  const SEMESTER = { 1: 'Học kỳ 1', 2: 'Học kỳ 2', 3: 'Học kỳ hè' };
  const LOADING = `<tr><td colspan="6"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // Ngày từ server có dạng 2026-12-15T00:00:00, ô nhập ngày cần dạng 2026-12-15
  const toInputDate = (s) => (s ? s.slice(0, 10) : '');

  function timeText(p) {
    if (p.startDate && p.endDate) return `${UI.fmtDate(p.startDate)} - ${UI.fmtDate(p.endDate)}`;
    if (p.startDate) return `Từ ${UI.fmtDate(p.startDate)}`;
    if (p.endDate) return `Đến ${UI.fmtDate(p.endDate)}`;
    return '<span class="text-muted">—</span>';
  }

  // ---------- Nạp dữ liệu ----------
  async function load() {
    $('rows').innerHTML = LOADING;
    try {
      periods = await API.get('/api/exam-periods');
      render();
    } catch (err) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
    }
  }

  const pageRows = catalogue(['name', 'academicYear', 'semester', 'startDate', 'isClosed'], render);
  function render() {
    const kw = $('kw').value.trim().toLowerCase();
    const st = $('f-status').value;
    const list = periods.filter(
      (p) =>
        (!kw || p.name.toLowerCase().includes(kw) || p.academicYear.includes(kw)) &&
        (!st || (st === 'closed') === p.isClosed)
    );

    $('summary').textContent =
      list.length === periods.length
        ? `Tổng cộng ${periods.length} đợt thi`
        : `Hiển thị ${list.length} / ${periods.length} đợt thi`;

    if (list.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="6"><div class="empty"><i class="bi bi-calendar-event"></i>Không có đợt thi phù hợp</div></td></tr>`;
      return;
    }
    $('rows').innerHTML = pageRows(list)
      .map(
        (p) => `
      <tr>
        <td><b>${UI.esc(p.name)}</b></td>
        <td>${UI.esc(p.academicYear)}</td>
        <td>${UI.esc(SEMESTER[p.semester] || p.semester)}</td>
        <td>${timeText(p)}</td>
        <td>${
          p.isClosed
            ? '<span class="badge badge-gray"><i class="bi bi-lock-fill"></i>Đã đóng</span>'
            : '<span class="badge badge-green"><i class="bi bi-unlock"></i>Đang mở</span>'
        }</td>
        <td class="actions">
          <button class="btn-icon" data-act="edit" data-id="${p.id}" title="Sửa"><i class="bi bi-pencil-square"></i></button>
          <button class="btn-icon" data-act="close" data-id="${p.id}" title="${p.isClosed ? 'Mở lại đợt thi' : 'Đóng đợt thi'}">
            <i class="bi bi-${p.isClosed ? 'unlock' : 'lock'}"></i>
          </button>
        </td>
      </tr>`
      )
      .join('');
  }

  // ---------- Hộp thoại ----------
  const { openModal, closeModal } = UI;
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') closeModal('period-modal');
  });

  function openForm(p) {
    editingId = p ? p.id : null;
    $('pm-title').textContent = p ? 'Sửa đợt thi' : 'Thêm đợt thi';
    $('p-name').value = p ? p.name : '';
    $('p-year').value = p ? p.academicYear : '';
    $('p-sem').value = p ? String(p.semester) : '';
    $('p-start').value = p ? toInputDate(p.startDate) : '';
    $('p-end').value = p ? toInputDate(p.endDate) : '';
    openModal('period-modal');
    $('p-name').focus();
  }
  $('add-btn').addEventListener('click', () => openForm(null));

  $('period-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const name = $('p-name').value.trim();
    const academicYear = $('p-year').value.trim();
    const semester = Number($('p-sem').value);
    const startDate = $('p-start').value || null;
    const endDate = $('p-end').value || null;

    if (!name) return UI.fieldError('p-name', 'Vui lòng nhập tên đợt thi');

    const m = academicYear.match(/^(\d{4})-(\d{4})$/);
    if (!m || Number(m[2]) !== Number(m[1]) + 1)
      return UI.fieldError('p-year', 'Năm học phải có dạng 2026-2027 (hai năm liên tiếp)');
    if (!semester) return UI.fieldError('p-sem', 'Vui lòng chọn học kỳ');
    if (startDate && endDate && endDate < startDate)
      return UI.fieldError('p-end', 'Ngày kết thúc phải sau hoặc bằng ngày bắt đầu');

    const body = { name, academicYear, semester, startDate, endDate };
    const btn = $('pm-submit');
    UI.setLoading(btn, true, 'Đang lưu...');
    try {
      if (editingId) {
        await API.put(`/api/exam-periods/${editingId}`, body);
        UI.success('Đã cập nhật đợt thi');
      } else {
        await API.post('/api/exam-periods', body);
        UI.success('Đã thêm đợt thi');
      }
      closeModal('period-modal');
      load();
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Đóng / mở lại ----------
  async function toggleClose(p) {
    const closing = !p.isClosed;
    const ok = await UI.confirm({
      title: closing ? 'Đóng đợt thi' : 'Mở lại đợt thi',
      message: closing
        ? `Đóng đợt thi "${p.name}"? Giáo viên sẽ không gắn đề mới vào đợt này được nữa.`
        : `Mở lại đợt thi "${p.name}"?`,
      confirmText: closing ? 'Đóng' : 'Mở lại',
      danger: closing
    });
    if (!ok) return;

    try {
      await API.put(`/api/exam-periods/${p.id}/close`, { isClosed: closing });
      UI.success(closing ? 'Đã đóng đợt thi' : 'Đã mở lại đợt thi');
      load();
    } catch (err) {
      UI.error(err.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-act]');
    if (!btn) return;
    const p = periods.find((x) => x.id === Number(btn.dataset.id));
    if (!p) return;
    if (btn.dataset.act === 'edit') openForm(p);
    else if (btn.dataset.act === 'close') toggleClose(p);
  });

  $('kw').addEventListener('input', UI.debounce(render, 200));
  $('f-status').addEventListener('change', render);

  load();
}
