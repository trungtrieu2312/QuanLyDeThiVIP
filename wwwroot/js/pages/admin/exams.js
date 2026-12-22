const me = Layout.init({ title: 'Tất cả đề thi', roles: ['Admin'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 15;

  let all = []; // kết quả sau khi lọc ở server
  let page = 1;
  const orderRows = tableControls(
    [
      'code',
      'title',
      (e) => deptMap[e.departmentId],
      'creatorName',
      'examPeriodName',
      'questionCount',
      'status',
      'updatedAt'
    ],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      render();
    },
    PAGE_SIZE
  );
  let deptMap = {}; // id bộ môn -> tên
  let requestNo = 0;

  const LOADING = `<tr><td colspan="9"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // ---------- Nạp các ô chọn ----------
  async function loadLookups() {
    const [depts, teachers, periods] = await Promise.all([
      API.get('/api/departments'),
      API.get('/api/users' + qs({ role: 'GiaoVien' })),
      API.get('/api/exam-periods')
    ]);
    depts.forEach((d) => {
      deptMap[d.id] = d.name;
    });

    $('f-dept').innerHTML =
      '<option value="">Tất cả bộ môn</option>' +
      depts.map((d) => `<option value="${d.id}">${UI.esc(d.name)}</option>`).join('');
    $('f-teacher').innerHTML =
      '<option value="">Tất cả giáo viên</option>' +
      teachers.map((t) => `<option value="${t.id}">${UI.esc(t.fullName)}</option>`).join('');
    $('f-period').innerHTML =
      '<option value="">Tất cả đợt thi</option>' +
      periods.map((p) => `<option value="${p.id}">${UI.esc(p.name)}</option>`).join('');
    $('f-status').innerHTML =
      '<option value="">Tất cả trạng thái</option>' +
      Object.entries(UI.STATUS)
        .map(([k, v]) => `<option value="${k}">${UI.esc(v.text)}</option>`)
        .join('');
  }

  // ---------- Nạp danh sách đề ----------
  async function load() {
    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/admin/exams' +
          qs({
            keyword: $('kw').value.trim(),
            departmentId: $('f-dept').value,
            createdBy: $('f-teacher').value,
            examPeriodId: $('f-period').value,
            status: $('f-status').value
          })
      );
      if (no !== requestNo) return;
      all = data;
      page = 1;
      render();
    } catch (err) {
      if (no !== requestNo) return;
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function render() {
    const filtering =
      $('kw').value.trim() ||
      $('f-dept').value ||
      $('f-teacher').value ||
      $('f-period').value ||
      $('f-status').value;
    $('summary').textContent = filtering ? `Tìm thấy ${all.length} đề thi` : `Tổng cộng ${all.length} đề thi`;

    if (all.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-files"></i>Không có đề thi phù hợp</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const slice = orderRows(all).slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    $('rows').innerHTML = slice
      .map(
        (e) => `
      <tr>
        <td><b>${UI.esc(e.code)}</b></td>
        <td>
          <div>${UI.esc(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${UI.esc(e.subjectCode)} · ${UI.esc(e.subjectName)}</div>
        </td>
        <td>${UI.esc(deptMap[e.departmentId] || '—')}</td>
        <td>${UI.esc(e.creatorName)}</td>
        <td>${e.examPeriodName ? UI.esc(e.examPeriodName) : '<span class="text-muted">—</span>'}</td>
        <td>${e.questionCount}</td>
        <td>${UI.statusBadge(e.status)}</td>
        <td>${UI.fmtDateTime(e.updatedAt)}</td>
        <td class="actions"><button class="btn-icon" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button></td>
      </tr>`
      )
      .join('');

    Pager.render($('pager'), { page, pageSize: PAGE_SIZE, total: all.length }, (p) => {
      page = p;
      render();
    });
  }

  // ---------- Chi tiết đề ----------
  const { openModal, closeModal } = UI;
  $('detail-modal').addEventListener('click', (e) => {
    if (e.target.id === 'detail-modal') closeModal('detail-modal');
  });
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape') closeModal('detail-modal');
  });

  const info = (label, value) => `<div class="info-item"><small>${label}</small>${value}</div>`;

  function questionHtml(q) {
    const options = q.options
      .map(
        (o) => `
      <div class="opt ${o.isCorrect ? 'correct' : ''}">
        ${UI.esc(o.label)}. ${UI.esc(o.content)}
        ${o.isCorrect ? '<i class="bi bi-check-circle-fill" style="color: var(--success)"></i>' : ''}
      </div>`
      )
      .join('');

    return `
      <div class="q-item">
        <div class="q-head">
          <b>Câu ${q.orderNo}</b>
          <span class="badge badge-blue">${UI.esc(Labels.QUESTION_TYPE[q.questionType] || q.questionType)}</span>
          <span class="badge badge-gray">${UI.esc(Labels.DIFFICULTY[q.difficulty] || q.difficulty)}</span>
          <span class="badge badge-amber">${q.score} điểm</span>
        </div>
        <div class="q-content">${UI.esc(q.content)}</div>
        ${options}
      </div>`;
  }

  function historyHtml(list) {
    if (!list.length) return '<div class="text-muted">Chưa có lịch sử</div>';
    return `<ul class="timeline">${list
      .map((h) => {
        const change =
          h.fromStatus && h.fromStatus !== h.toStatus
            ? `${UI.statusBadge(h.fromStatus)} <i class="bi bi-arrow-right"></i> ${UI.statusBadge(h.toStatus)}`
            : UI.statusBadge(h.toStatus);
        return `
        <li class="tl-item">
          <div class="flex items-center wrap gap-8">${Labels.badge(Labels.HISTORY_ACTION, h.action)} ${change}</div>
          <div class="tl-meta"><i class="bi bi-person"></i> ${UI.esc(h.performerName)} · ${UI.fmtDateTime(h.createdAt)}</div>
          ${h.comment ? `<div class="tl-comment">${UI.esc(h.comment)}</div>` : ''}
        </li>`;
      })
      .join('')}</ul>`;
  }

  async function openDetail(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    openModal('detail-modal');

    try {
      const [exam, history] = await Promise.all([
        API.get(`/api/admin/exams/${id}`),
        API.get(`/api/admin/exams/${id}/history`)
      ]);

      const sum = exam.questions.reduce((t, q) => t + Number(q.score), 0);
      const sumWarn =
        Math.abs(sum - Number(exam.totalScore)) > 0.001
          ? ` <span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Không khớp</span>`
          : '';

      $('dt-title').textContent = `${exam.code} - ${exam.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${info('Trạng thái', UI.statusBadge(exam.status))}
          ${info('Môn học', UI.esc(exam.subjectCode + ' · ' + exam.subjectName))}
          ${info('Bộ môn', UI.esc(deptMap[exam.departmentId] || '—'))}
          ${info('Đợt thi', exam.examPeriodName ? UI.esc(exam.examPeriodName) : '—')}
          ${info('Giáo viên soạn', UI.esc(exam.creatorName))}
          ${info('Loại đề', UI.esc(Labels.EXAM_TYPE[exam.examType] || exam.examType))}
          ${info('Thời gian làm bài', exam.durationMinutes + ' phút')}
          ${info('Tổng điểm', exam.totalScore)}
          ${info('Tổng điểm các câu', sum + sumWarn)}
          ${info('Tạo lúc', UI.fmtDateTime(exam.createdAt))}
          ${info('Gửi duyệt lúc', UI.fmtDateTime(exam.submittedAt))}
          ${info('Duyệt lúc', UI.fmtDateTime(exam.approvedAt))}
        </div>
        ${exam.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${UI.esc(exam.notes)}</div></div>` : ''}

        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${exam.questions.length})</div>
        ${exam.questions.length ? exam.questions.map(questionHtml).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${historyHtml(history)}`;
    } catch (err) {
      closeModal('detail-modal');
      UI.error(err.message);
    }
  }

  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-id]');
    if (btn) openDetail(Number(btn.dataset.id));
  });

  // ---------- Lọc ----------
  $('kw').addEventListener('input', UI.debounce(load, 300));
  ['f-dept', 'f-teacher', 'f-period', 'f-status'].forEach((id) => $(id).addEventListener('change', load));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-dept', 'f-teacher', 'f-period', 'f-status'].forEach((id) => {
      $(id).value = '';
    });
    load();
  });

  // ---------- Chạy lần đầu ----------
  loadLookups()
    .then(() => {
      load();
      // Cho phép mở thẳng một đề: /admin/exams.html?open=3
      const open = Number(new URLSearchParams(location.search).get('open'));
      if (open) openDetail(open);
    })
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML =
        `<tr><td colspan="9"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
    });
}
