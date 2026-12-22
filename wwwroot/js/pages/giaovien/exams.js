const me = Layout.init({ title: 'Đề thi của tôi', roles: ['GiaoVien'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 10;
  const isEditable = (status) => status === 'Draft' || status === 'NeedsRevision';

  let all = [];
  let page = 1;
  const orderRows = tableControls(
    ['code', 'title', 'examPeriodName', 'questionCount', 'status', 'updatedAt'],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      render();
    },
    PAGE_SIZE
  );
  let requestNo = 0;
  let commentCache = {}; // id đề -> nhận xét gần nhất khi bị trả về

  const LOADING = `<tr><td colspan="7"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;

  // Gửi đề từ trang đăng sang (exam-edit.html) báo về bằng ?sent=1
  if (new URLSearchParams(location.search).get('sent')) {
    UI.success('Đã gửi đề cho Trưởng bộ môn duyệt');
    history.replaceState(null, '', location.pathname);
  }

  // ---------- Nạp các ô chọn ----------
  async function loadLookups() {
    const [subjects, periods] = await Promise.all([
      API.get('/api/subjects' + qs({ departmentId: me.departmentId })),
      API.get('/api/exam-periods')
    ]);
    $('f-subject').innerHTML =
      '<option value="">Tất cả môn học</option>' +
      subjects.map((s) => `<option value="${s.id}">${UI.esc(s.code)} - ${UI.esc(s.name)}</option>`).join('');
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
        '/api/exams' +
          qs({
            keyword: $('kw').value.trim(),
            subjectId: $('f-subject').value,
            examPeriodId: $('f-period').value,
            status: $('f-status').value
          })
      );
      if (no !== requestNo) return;
      all = data;
      commentCache = {};
      page = 1;
      render();
    } catch (err) {
      if (no !== requestNo) return;
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function render() {
    const filtering =
      $('kw').value.trim() || $('f-subject').value || $('f-period').value || $('f-status').value;
    $('summary').textContent = filtering ? `Tìm thấy ${all.length} đề thi` : `Bạn có ${all.length} đề thi`;

    if (all.length === 0) {
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-file-earmark-text"></i>${filtering ? 'Không có đề thi phù hợp' : 'Bạn chưa soạn đề nào. Bấm "Soạn đề mới" để bắt đầu.'}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const slice = orderRows(all).slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    $('rows').innerHTML = slice.map(rowHtml).join('');
    Pager.render($('pager'), { page, pageSize: PAGE_SIZE, total: all.length }, (p) => {
      page = p;
      render();
    });
    loadRevisionComments(slice);
  }

  function rowHtml(e) {
    const editable = isEditable(e.status);
    const noPeriod = e.examPeriodName
      ? UI.esc(e.examPeriodName)
      : '<span class="text-muted">Chưa chọn</span>';
    return `
      <tr>
        <td><b>${UI.esc(e.code)}</b></td>
        <td>
          <div>${UI.esc(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${UI.esc(e.subjectCode)} · ${UI.esc(e.subjectName)}</div>
          ${e.status === 'NeedsRevision' ? `<div id="cm-${e.id}" style="font-size: 13px; color: var(--danger)"></div>` : ''}
        </td>
        <td>${noPeriod}</td>
        <td>${e.questionCount}</td>
        <td>${UI.statusBadge(e.status)}</td>
        <td>${UI.fmtDateTime(e.updatedAt)}</td>
        <td class="actions">
          <button class="btn-icon" data-act="view" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button>
          ${editable ? `<a class="btn-icon" style="display: inline-block" href="/giaovien/exam-edit.html?id=${e.id}" title="Sửa đề"><i class="bi bi-pencil-square"></i></a>` : ''}
          ${editable ? `<button class="btn-icon" data-act="send" data-id="${e.id}" title="Gửi duyệt"><i class="bi bi-send"></i></button>` : ''}
        </td>
      </tr>`;
  }

  // Đề bị trả về: hiện nhận xét của Trưởng bộ môn ngay dưới tiêu đề
  function loadRevisionComments(items) {
    items
      .filter((e) => e.status === 'NeedsRevision')
      .forEach(async (e) => {
        if (!(e.id in commentCache)) {
          try {
            const history = await API.get(`/api/exams/${e.id}/history`);
            const rejected = [...history].reverse().find((h) => h.action === 'Reject');
            commentCache[e.id] = rejected ? rejected.comment : null;
          } catch {
            commentCache[e.id] = null;
          }
        }
        const el = $('cm-' + e.id);
        const text = commentCache[e.id];
        if (el && text) {
          const short = text.length > 120 ? text.slice(0, 120) + '…' : text;
          el.innerHTML = `<i class="bi bi-chat-left-text"></i> Nhận xét: ${UI.esc(short)}`;
        }
      });
  }

  // ---------- Gửi duyệt ----------
  async function sendExam(exam) {
    if (!exam.examPeriodId) {
      UI.error(
        'Đề chưa chọn đợt thi. Hãy sửa đề và chọn đợt thi trước khi gửi duyệt (Khảo thí không in được đề thiếu đợt thi).'
      );
      return false;
    }
    const ok = await UI.confirm({
      title: 'Gửi duyệt',
      message: `Gửi đề ${exam.code} cho Trưởng bộ môn duyệt? Trong lúc chờ duyệt bạn không sửa được đề.`,
      confirmText: 'Gửi duyệt'
    });
    if (!ok) return false;

    try {
      await API.post(`/api/exams/${exam.id}/submit`);
      UI.success('Đã gửi đề cho Trưởng bộ môn duyệt');
      return true;
    } catch (err) {
      UI.error(err.message); // gồm cả danh sách lỗi cụ thể nếu đề chưa đủ điều kiện
      return false;
    }
  }

  // ---------- Hộp thoại chi tiết ----------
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
    $('dt-actions').innerHTML = '';
    openModal('detail-modal');

    try {
      const [exam, history] = await Promise.all([
        API.get(`/api/exams/${id}`),
        API.get(`/api/exams/${id}/history`)
      ]);

      // Đề đang bị trả về: đưa nhận xét lên đầu
      let revision = '';
      if (exam.status === 'NeedsRevision') {
        const rejected = [...history].reverse().find((h) => h.action === 'Reject');
        if (rejected) {
          revision = `
            <div class="alert alert-warning">
              <i class="bi bi-chat-left-text-fill"></i>
              <div>
                <b>Trưởng bộ môn yêu cầu chỉnh sửa</b> (${UI.esc(rejected.performerName)}, ${UI.fmtDateTime(rejected.createdAt)})
                <div class="msg mt-8">${UI.esc(rejected.comment || '(không có nhận xét)')}</div>
              </div>
            </div>`;
        }
      }

      const sum = exam.questions.reduce((t, q) => t + Number(q.score), 0);
      $('dt-title').textContent = `${exam.code} - ${exam.title}`;
      $('dt-body').innerHTML = `
        ${revision}
        <div class="info-grid">
          ${info('Trạng thái', UI.statusBadge(exam.status))}
          ${info('Môn học', UI.esc(exam.subjectCode + ' · ' + exam.subjectName))}
          ${info('Đợt thi', exam.examPeriodName ? UI.esc(exam.examPeriodName) : '—')}
          ${info('Loại đề', UI.esc(Labels.EXAM_TYPE[exam.examType] || exam.examType))}
          ${info('Thời gian làm bài', exam.durationMinutes + ' phút')}
          ${info('Tổng điểm', exam.totalScore)}
          ${info('Tổng điểm các câu', sum)}
          ${info('Gửi duyệt lúc', UI.fmtDateTime(exam.submittedAt))}
          ${info('Duyệt lúc', UI.fmtDateTime(exam.approvedAt))}
        </div>
        ${exam.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${UI.esc(exam.notes)}</div></div>` : ''}

        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${exam.questions.length})</div>
        ${exam.questions.length ? exam.questions.map(questionHtml).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${historyHtml(history)}`;

      if (isEditable(exam.status)) {
        $('dt-actions').innerHTML = `
          <a class="btn btn-secondary" href="/giaovien/exam-edit.html?id=${exam.id}"><i class="bi bi-pencil-square"></i> Sửa đề</a>
          <button class="btn" id="dt-send"><i class="bi bi-send"></i> Gửi duyệt</button>`;
        $('dt-send').addEventListener('click', async () => {
          if (await sendExam(exam)) {
            closeModal('detail-modal');
            load();
          }
        });
      }
    } catch (err) {
      closeModal('detail-modal');
      UI.error(err.message);
    }
  }

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', async (e) => {
    const btn = e.target.closest('button[data-act]');
    if (!btn) return;
    const id = Number(btn.dataset.id);

    if (btn.dataset.act === 'view') openDetail(id);
    else if (btn.dataset.act === 'send') {
      const exam = all.find((x) => x.id === id);
      if (exam && (await sendExam(exam))) load();
    }
  });

  // ---------- Tìm kiếm và lọc ----------
  $('kw').addEventListener('input', UI.debounce(load, 300));
  ['f-subject', 'f-period', 'f-status'].forEach((id) => $(id).addEventListener('change', load));
  $('clear-filter').addEventListener('click', () => {
    $('kw').value = '';
    ['f-subject', 'f-period', 'f-status'].forEach((id) => {
      $(id).value = '';
    });
    load();
  });

  loadLookups()
    .then(async () => {
      const query = new URLSearchParams(location.search);
      if ([...$('f-status').options].some((o) => o.value === query.get('status')))
        $('f-status').value = query.get('status');
      await load();
      if (Number(query.get('open'))) openDetail(Number(query.get('open')));
    })
    .catch((err) => {
      UI.error(err.message);
      $('rows').innerHTML =
        `<tr><td colspan="7"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(err.message)}</div></td></tr>`;
    });
}
