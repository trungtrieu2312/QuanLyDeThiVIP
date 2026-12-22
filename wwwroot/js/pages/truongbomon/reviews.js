const me = Layout.init({ title: 'Duyệt đề thi', roles: ['TruongBoMon'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 10;

  let all = [];
  let page = 1;
  const orderRows = tableControls(
    ['code', 'title', 'creatorName', 'examPeriodName', 'questionCount', 'status', 'submittedAt'],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      render();
    },
    PAGE_SIZE
  );
  let requestNo = 0;
  let isHead = false; // có phải Trưởng bộ môn được gán cho bộ môn không
  let currentExam = null; // đề đang mở trong hộp thoại
  let currentWarnings = []; // cảnh báo nội dung của đề đang mở
  let decision = null; // 'approve' | 'reject'

  const COLS = 8;
  const LOADING = `<tr><td colspan="${COLS}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const errorRow = (msg) =>
    `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  // ---------- Danh sách đề ----------
  async function load() {
    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/reviews' +
          qs({
            keyword: $('kw').value.trim(),
            subjectId: $('f-subject').value,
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
      $('rows').innerHTML = errorRow(err.message);
      $('summary').textContent = 'Không tải được dữ liệu';
      $('pager').innerHTML = '';
    }
  }

  function render() {
    const status = $('f-status').value;
    const filtering = $('kw').value.trim() || $('f-subject').value || $('f-period').value;

    // Đang xem đề chờ duyệt: đề gửi sớm nhất đứng đầu để duyệt theo thứ tự
    const list =
      status === 'Pending'
        ? [...all].sort((a, b) => (a.submittedAt || '').localeCompare(b.submittedAt || ''))
        : all;

    if (status === 'Pending' && !filtering) {
      $('summary').textContent = list.length
        ? `Có ${list.length} đề đang chờ bạn duyệt`
        : 'Không có đề nào đang chờ duyệt';
    } else {
      $('summary').textContent =
        filtering || status ? `Tìm thấy ${list.length} đề thi` : `Bộ môn có ${list.length} đề thi đã gửi`;
    }

    if (list.length === 0) {
      const msg =
        status === 'Pending' && !filtering ? 'Hiện không có đề nào chờ duyệt' : 'Không có đề thi phù hợp';
      $('rows').innerHTML =
        `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-${status === 'Pending' ? 'check2-circle' : 'files'}"></i>${msg}</div></td></tr>`;
      $('pager').innerHTML = '';
      return;
    }

    const slice = orderRows(list).slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
    $('rows').innerHTML = slice
      .map(
        (e) => `
      <tr>
        <td><b>${UI.esc(e.code)}</b></td>
        <td>
          <div>${UI.esc(e.title)}</div>
          <div class="text-muted" style="font-size: 13px">${UI.esc(e.subjectCode)} · ${UI.esc(e.subjectName)}</div>
        </td>
        <td>${UI.esc(e.creatorName)}</td>
        <td>${e.examPeriodName ? UI.esc(e.examPeriodName) : '<span class="text-muted">—</span>'}</td>
        <td>${e.questionCount}</td>
        <td>${UI.statusBadge(e.status)}</td>
        <td>${UI.fmtDateTime(e.submittedAt)}</td>
        <td class="actions">
          ${
            e.status === 'Pending'
              ? `<button class="btn btn-sm" data-id="${e.id}"><i class="bi bi-clipboard-check"></i> Xem xét</button>`
              : `<button class="btn-icon" data-id="${e.id}" title="Xem chi tiết"><i class="bi bi-eye"></i></button>`
          }
        </td>
      </tr>`
      )
      .join('');

    Pager.render($('pager'), { page, pageSize: PAGE_SIZE, total: list.length }, (p) => {
      page = p;
      render();
    });
  }

  // ---------- Hộp thoại ----------
  const { openModal, closeModal } = UI;
  $('detail-modal').addEventListener('click', (e) => {
    if (e.target.id === 'detail-modal') closeModal('detail-modal');
  });
  document.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape') return;
    // Đang mở hộp nhận xét thì chỉ đóng hộp đó, giữ lại hộp chi tiết bên dưới
    if (!$('decision-modal').classList.contains('hidden')) closeModal('decision-modal');
    else closeModal('detail-modal');
  });

  // ---------- Xem và đánh giá đề ----------
  async function openDetail(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    $('dt-actions').innerHTML = '';
    currentExam = null;
    openModal('detail-modal');

    try {
      const [res, history] = await Promise.all([
        API.get(`/api/reviews/${id}`),
        API.get(`/api/reviews/${id}/history`)
      ]);
      const exam = res.exam;
      const s = res.summary;
      currentExam = exam;
      currentWarnings = s.contentWarnings || [];

      const scoreOk = Math.abs(s.sumOfQuestionScores - s.examTotalScore) < 0.001;
      const typeBadges =
        Object.entries(s.byType)
          .map(
            ([k, c]) => `<span class="badge badge-blue">${UI.esc(Labels.QUESTION_TYPE[k] || k)}: ${c}</span>`
          )
          .join(' ') || '—';
      const diffBadges =
        Object.entries(s.byDifficulty)
          .map(([k, c]) => `<span class="badge badge-gray">${UI.esc(Labels.DIFFICULTY[k] || k)}: ${c}</span>`)
          .join(' ') || '—';

      const warnings = currentWarnings.length
        ? `<div class="alert alert-warning"><i class="bi bi-exclamation-triangle-fill"></i>
             <div><b>Hệ thống phát hiện vấn đề về nội dung đề:</b><div class="msg">• ${currentWarnings.map(UI.esc).join('\n• ')}</div></div></div>`
        : '';

      $('dt-title').textContent = `${exam.code} - ${exam.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${ExamView.info('Trạng thái', UI.statusBadge(exam.status))}
          ${ExamView.info('Môn học', UI.esc(exam.subjectCode + ' · ' + exam.subjectName))}
          ${ExamView.info('Giáo viên soạn', UI.esc(exam.creatorName))}
          ${ExamView.info('Đợt thi', exam.examPeriodName ? UI.esc(exam.examPeriodName) : '—')}
          ${ExamView.info('Loại đề', UI.esc(Labels.EXAM_TYPE[exam.examType] || exam.examType))}
          ${ExamView.info('Thời gian làm bài', exam.durationMinutes + ' phút')}
          ${ExamView.info('Gửi duyệt lúc', UI.fmtDateTime(exam.submittedAt))}
          ${ExamView.info('Duyệt lúc', UI.fmtDateTime(exam.approvedAt))}
        </div>
        ${exam.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${UI.esc(exam.notes)}</div></div>` : ''}

        <div class="section-title"><i class="bi bi-bar-chart-line"></i> Thống kê để đánh giá</div>
        <div class="info-grid">
          ${ExamView.info('Số câu hỏi', s.questionCount)}
          ${ExamView.info(
            'Tổng điểm các câu / điểm của đề',
            `${s.sumOfQuestionScores} / ${s.examTotalScore} ` +
              (scoreOk
                ? '<span class="badge badge-green"><i class="bi bi-check"></i>Khớp</span>'
                : '<span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Không khớp</span>')
          )}
          ${ExamView.info('Theo loại câu', typeBadges)}
          ${ExamView.info('Theo độ khó', diffBadges)}
        </div>
        ${warnings}

        <div class="section-title"><i class="bi bi-list-ol"></i> Câu hỏi (${exam.questions.length})</div>
        ${exam.questions.length ? exam.questions.map(ExamView.questionHtml).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        ${ExamView.historyHtml(history)}`;

      const items = [...$('dt-body').querySelectorAll('.q-item')];
      if (items.length) {
        const rail = document.createElement('div');
        rail.className = 'review-rail';
        rail.innerHTML =
          '<strong>Đến câu</strong><select aria-label="Đến câu hỏi">' +
          items.map((_, i) => `<option value="${i}">${i + 1} / ${items.length}</option>`).join('') +
          '</select><button class="btn btn-secondary btn-sm">Xem</button><button class="btn btn-secondary btn-sm">Ẩn đáp án</button>';
        const [go, toggle] = rail.querySelectorAll('button');
        const select = rail.querySelector('select');
        go.onclick = select.onchange = () => items[Number(select.value)].scrollIntoView({ block: 'start' });
        toggle.onclick = () => {
          const hide = $('dt-body').classList.toggle('hide-key');
          toggle.textContent = hide ? 'Hiện đáp án' : 'Ẩn đáp án';
        };
        $('dt-body').classList.remove('hide-key');
        $('dt-body').prepend(rail);
        $('dt-body').scrollTop = 0;
      }
      // Nút duyệt chỉ có khi đề đang chờ duyệt và bạn là Trưởng bộ môn được gán
      if (exam.status === 'Pending') {
        if (isHead) {
          $('dt-actions').innerHTML = `
            <button type="button" class="btn btn-danger" id="btn-reject"><i class="bi bi-arrow-return-left"></i> Yêu cầu chỉnh sửa</button>
            <button type="button" class="btn btn-success" id="btn-approve"><i class="bi bi-check-lg"></i> Duyệt đề</button>`;
          $('btn-reject').addEventListener('click', () => openDecision('reject'));
          $('btn-approve').addEventListener('click', () => openDecision('approve'));
        } else {
          $('dt-actions').innerHTML =
            `<span class="text-muted"><i class="bi bi-info-circle"></i> Bạn chưa được gán làm Trưởng bộ môn nên chưa duyệt được</span>`;
        }
      }
    } catch (err) {
      closeModal('detail-modal');
      UI.error(err.message);
    }
  }

  // ---------- Duyệt hoặc trả về ----------
  function openDecision(kind) {
    decision = kind;
    const approve = kind === 'approve';

    $('dc-icon').className = 'bi bi-' + (approve ? 'check-circle-fill' : 'arrow-return-left');
    $('dc-icon').style.color = approve ? 'var(--success)' : 'var(--danger)';
    $('dc-title').textContent = approve ? 'Duyệt đề thi' : 'Yêu cầu chỉnh sửa';
    $('dc-desc').textContent = approve
      ? `Duyệt đề ${currentExam.code}? Sau khi duyệt, giáo viên không sửa được đề nữa và đề chuyển sang phòng Khảo thí.`
      : `Trả đề ${currentExam.code} về cho ${currentExam.creatorName} chỉnh sửa. Giáo viên sẽ đọc nhận xét của bạn rồi sửa và gửi lại.`;
    $('dc-label').textContent = approve ? 'Nhận xét (không bắt buộc)' : 'Nhận xét cho giáo viên (bắt buộc)';
    $('dc-hint').textContent = approve
      ? ''
      : 'Nêu rõ cần sửa gì ở câu nào để giáo viên chỉnh đúng. Nhận xét được lưu vào lịch sử.';
    $('dc-comment').value = '';

    const warn = approve && currentWarnings.length > 0;
    $('dc-warn').classList.toggle('hidden', !warn);
    if (warn) $('dc-warn-text').textContent = 'Đề còn vấn đề về nội dung:\n• ' + currentWarnings.join('\n• ');

    $('dc-submit').className = 'btn ' + (approve ? 'btn-success' : 'btn-danger');
    $('dc-submit').innerHTML = approve
      ? '<i class="bi bi-check-lg"></i> Duyệt đề'
      : '<i class="bi bi-arrow-return-left"></i> Trả về';

    openModal('decision-modal');
    $('dc-comment').focus();
  }

  $('decision-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const comment = $('dc-comment').value.trim();
    if (decision === 'reject' && !comment)
      return UI.fieldError('dc-comment', 'Vui lòng nhập nhận xét khi yêu cầu chỉnh sửa');

    const btn = $('dc-submit');
    UI.setLoading(btn, true, 'Đang xử lý...');
    try {
      await API.post(`/api/reviews/${currentExam.id}/${decision}`, { comment: comment || null });
      UI.success(decision === 'approve' ? 'Đã duyệt đề thi' : 'Đã trả đề về cho giáo viên chỉnh sửa');
      closeModal('decision-modal');
      closeModal('detail-modal');
      load();
    } catch (err) {
      UI.error(err.message);
      if (err.status === 409) {
        // đề vừa bị người khác xử lý: làm mới lại
        closeModal('decision-modal');
        closeModal('detail-modal');
        load();
      }
    } finally {
      UI.setLoading(btn, false);
    }
  });

  // ---------- Bấm nút trong bảng ----------
  $('rows').addEventListener('click', (e) => {
    const btn = e.target.closest('button[data-id]');
    if (btn) openDetail(Number(btn.dataset.id));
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

  // ---------- Chạy lần đầu ----------
  async function init() {
    try {
      const profile = await API.get('/api/auth/me');
      if (!profile.departmentId) {
        $('rows').innerHTML = errorRow('Tài khoản của bạn chưa thuộc bộ môn nào, hãy liên hệ quản trị viên');
        $('summary').textContent = '';
        return;
      }

      const [dept, subjects, periods] = await Promise.all([
        API.get('/api/departments/' + profile.departmentId),
        API.get('/api/subjects' + qs({ departmentId: profile.departmentId })),
        API.get('/api/exam-periods')
      ]);

      isHead = dept.headUserId === me.id;
      if (!isHead) {
        $('head-warning').innerHTML = `
          <div class="alert alert-warning">
            <i class="bi bi-exclamation-triangle-fill"></i>
            <div>Bạn chưa được gán làm Trưởng bộ môn của <b>${UI.esc(dept.name)}</b> nên chỉ xem được đề, chưa duyệt được. Hãy liên hệ quản trị viên để được gán.</div>
          </div>`;
      }

      $('f-subject').innerHTML =
        '<option value="">Tất cả môn học</option>' +
        subjects
          .map((s) => `<option value="${s.id}">${UI.esc(s.code)} - ${UI.esc(s.name)}</option>`)
          .join('');
      $('f-period').innerHTML =
        '<option value="">Tất cả đợt thi</option>' +
        periods.map((p) => `<option value="${p.id}">${UI.esc(p.name)}</option>`).join('');
      // Trưởng bộ môn không thấy đề Nháp nên không có trạng thái này
      $('f-status').innerHTML =
        '<option value="">Tất cả trạng thái</option>' +
        Object.entries(UI.STATUS)
          .filter(([k]) => k !== 'Draft')
          .map(([k, v]) => `<option value="${k}">${UI.esc(v.text)}</option>`)
          .join('');
      $('f-status').value = 'Pending'; // mặc định chỉ hiện đề chờ duyệt

      const query = new URLSearchParams(location.search);
      if ([...$('f-status').options].some((o) => o.value === query.get('status')))
        $('f-status').value = query.get('status');
      await load();

      // Mở thẳng một đề: /truongbomon/reviews.html?open=3 (từ trang Lịch sử)
      const open = Number(new URLSearchParams(location.search).get('open'));
      if (open) openDetail(open);
    } catch (err) {
      UI.error(err.message);
      $('rows').innerHTML = errorRow(err.message);
    }
  }

  init();
}
