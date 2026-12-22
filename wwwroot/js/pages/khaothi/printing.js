const me = Layout.init({ title: 'Kiểm tra và in đề', roles: ['KhaoThi'] });
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);
  let PAGE_SIZE = 10;
  const COLS = 8;
  const SHOWN_STATUS = ['Approved', 'ReadyToPrint', 'Printed']; // Khảo thí chỉ thấy từ trạng thái Đã duyệt

  let all = [];
  let page = 1;
  const orderRows = tableControls(
    [
      'code',
      'title',
      (e) => deptMap[e.departmentId],
      'examPeriodName',
      'questionCount',
      'status',
      'approvedAt'
    ],
    (n) => {
      PAGE_SIZE = n;
      page = 1;
      render();
    },
    PAGE_SIZE
  );
  let requestNo = 0;
  let deptMap = {};
  let currentExam = null; // đề đang mở trong hộp thoại
  let validatedOk = false; // đã chạy kiểm tra hợp lệ và đạt (trong lần mở hộp thoại này)
  let busy = false; // đang xử lý, chống bấm nút hai lần

  const LOADING = `<tr><td colspan="${COLS}"><div class="loading-box"><span class="spinner spinner-dark"></span></div></td></tr>`;
  const errorRow = (msg) =>
    `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-exclamation-triangle"></i>${UI.esc(msg)}</div></td></tr>`;

  // ---------- Danh sách đề ----------
  async function load() {
    const no = ++requestNo;
    $('rows').innerHTML = LOADING;
    try {
      const data = await API.get(
        '/api/printing' +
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

  function actionButton(e) {
    if (e.status === 'Approved')
      return `<button class="btn btn-sm" data-id="${e.id}"><i class="bi bi-shield-check"></i> Kiểm tra</button>`;
    if (e.status === 'ReadyToPrint')
      return `<button class="btn btn-sm btn-success" data-id="${e.id}"><i class="bi bi-printer"></i> In / xuất PDF</button>`;
    return `<button class="btn btn-sm btn-secondary" data-id="${e.id}"><i class="bi bi-printer"></i> In lại</button>`;
  }

  function render() {
    const status = $('f-status').value;
    const filtering = $('kw').value.trim() || $('f-subject').value || $('f-period').value;

    // Đề đã duyệt chờ kiểm tra: đề duyệt sớm nhất đứng đầu
    const list =
      status === 'Approved'
        ? [...all].sort((a, b) => (a.approvedAt || '').localeCompare(b.approvedAt || ''))
        : all;

    if (status === 'Approved' && !filtering) {
      $('summary').textContent = list.length
        ? `Có ${list.length} đề đã duyệt đang chờ kiểm tra`
        : 'Không có đề nào đang chờ kiểm tra';
    } else {
      $('summary').textContent =
        filtering || status
          ? `Tìm thấy ${list.length} đề thi`
          : `Có ${list.length} đề thi từ trạng thái đã duyệt`;
    }

    if (list.length === 0) {
      const msg =
        status === 'Approved' && !filtering ? 'Hiện không có đề nào chờ kiểm tra' : 'Không có đề thi phù hợp';
      $('rows').innerHTML =
        `<tr><td colspan="${COLS}"><div class="empty"><i class="bi bi-${status === 'Approved' ? 'check2-circle' : 'files'}"></i>${msg}</div></td></tr>`;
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
        <td>${UI.esc(deptMap[e.departmentId] || '—')}</td>
        <td>${e.examPeriodName ? UI.esc(e.examPeriodName) : '<span class="badge badge-red"><i class="bi bi-exclamation-triangle"></i>Thiếu</span>'}</td>
        <td>${e.questionCount}</td>
        <td>${UI.statusBadge(e.status)}</td>
        <td>${UI.fmtDateTime(e.approvedAt)}</td>
        <td class="actions">${actionButton(e)}</td>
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
    if (e.key === 'Escape') closeModal('detail-modal');
  });

  // ---------- Kết quả kiểm tra hợp lệ ----------
  function renderValidation(result) {
    const ok = result.isValid;
    $('val-box').innerHTML = `
      <div class="alert alert-${ok ? 'success' : 'error'}">
        <i class="bi bi-${ok ? 'check-circle-fill' : 'x-circle-fill'}"></i>
        <div><b>${ok ? 'Đề hợp lệ, đạt cả 4 mục kiểm tra' : 'Đề chưa hợp lệ, cần xử lý các mục không đạt'}</b></div>
      </div>
      <ul style="list-style: none; margin: 0; padding: 0">
        ${result.items
          .map(
            (i) => `
          <li class="flex gap-8" style="padding: 8px 0; border-bottom: 1px solid var(--border)">
            <i class="bi bi-${i.passed ? 'check-circle-fill' : 'x-circle-fill'}"
               style="color: var(--${i.passed ? 'success' : 'danger'}); font-size: 18px"></i>
            <div>
              <b>${UI.esc(i.name)}</b>
              <div class="text-muted" style="font-size: 13px">${UI.esc(i.message)}</div>
            </div>
          </li>`
          )
          .join('')}
      </ul>`;
  }

  async function refreshHistory(id) {
    try {
      const history = await API.get(`/api/printing/${id}/history`);
      $('hist-box').innerHTML = ExamView.historyHtml(history);
    } catch {
      /* không quan trọng, giữ nguyên phần cũ */
    }
  }

  // ---------- Mở hộp thoại xử lý đề ----------
  async function openDetail(id) {
    $('dt-title').textContent = 'Chi tiết đề thi';
    $('dt-body').innerHTML = '<div class="loading-box"><span class="spinner spinner-dark"></span></div>';
    currentExam = null;
    validatedOk = false;
    openModal('detail-modal');

    try {
      const [exam, history] = await Promise.all([
        API.get(`/api/printing/${id}`),
        API.get(`/api/printing/${id}/history`)
      ]);
      currentExam = exam;

      const approved = exam.status === 'Approved';
      const printable = exam.status === 'ReadyToPrint' || exam.status === 'Printed';

      // Phần kiểm tra và xác nhận
      const checkSection = `
        <div class="section-title"><i class="bi bi-shield-check"></i> ${approved ? 'Kiểm tra và xác nhận đủ điều kiện in' : 'Kiểm tra hợp lệ'}</div>
        <div id="val-box"><div class="text-muted">Chưa kiểm tra. Bảng kiểm tra gồm 4 mục: trạng thái duyệt, đủ thông tin, đúng định dạng, đúng cấu trúc.</div></div>
        <div class="flex gap-8 wrap mt-16">
          <button type="button" class="btn btn-secondary" id="btn-validate"><i class="bi bi-shield-check"></i> ${approved ? 'Kiểm tra hợp lệ' : 'Kiểm tra lại'}</button>
          ${approved ? `<button type="button" class="btn btn-success" id="btn-ready" disabled><i class="bi bi-check2-circle"></i> Xác nhận đủ điều kiện in</button>` : ''}
        </div>
        ${approved ? '<div class="hint">Nút xác nhận chỉ sáng lên sau khi bảng kiểm tra đạt cả 4 mục. Hệ thống vẫn kiểm tra lại một lần nữa khi xác nhận.</div>' : ''}`;

      // Phần in và xuất PDF
      let printSection;
      if (printable) {
        printSection = `
          <div class="section-title"><i class="bi bi-printer"></i> In / xuất PDF</div>
          <div class="form-row">
            <div class="form-group">
              <label for="p-copies">Số bản</label>
              <input id="p-copies" type="number" min="1" max="500" value="1" class="form-control">
            </div>
            <div class="form-group">
              <label>Kiểu xuất</label>
              <div class="flex gap-12 wrap" style="padding-top: 8px">
                <label class="flex items-center gap-8"><input type="radio" name="p-type" value="PDF" checked> Tải file PDF</label>
                <label class="flex items-center gap-8"><input type="radio" name="p-type" value="Print"> Mở để in</label>
              </div>
            </div>
          </div>
          <button type="button" class="btn" id="btn-print"><i class="bi bi-printer"></i> In / xuất PDF</button>
          <div class="hint">
            File PDF chứa một bản đề và không có đáp án đúng. Số bản được ghi vào nhật ký, còn số tờ in thực tế chọn ở hộp thoại in.
            ${exam.status === 'ReadyToPrint' ? 'Lần xuất đầu tiên sẽ chuyển đề sang trạng thái Đã in.' : 'Đề đã in vẫn in lại được, mỗi lần đều được ghi vào lịch sử.'}
          </div>`;
      } else {
        printSection = `
          <div class="section-title"><i class="bi bi-printer"></i> In / xuất PDF</div>
          <div class="text-muted">Cần xác nhận đủ điều kiện in trước khi in hoặc xuất PDF.</div>`;
      }

      $('dt-title').textContent = `${exam.code} - ${exam.title}`;
      $('dt-body').innerHTML = `
        <div class="info-grid">
          ${ExamView.info('Trạng thái', UI.statusBadge(exam.status))}
          ${ExamView.info('Môn học', UI.esc(exam.subjectCode + ' · ' + exam.subjectName))}
          ${ExamView.info('Bộ môn', UI.esc(deptMap[exam.departmentId] || '—'))}
          ${ExamView.info('Giáo viên soạn', UI.esc(exam.creatorName))}
          ${ExamView.info('Đợt thi', exam.examPeriodName ? UI.esc(exam.examPeriodName) : '<span class="badge badge-red">Thiếu</span>')}
          ${ExamView.info('Loại đề', UI.esc(Labels.EXAM_TYPE[exam.examType] || exam.examType))}
          ${ExamView.info('Thời gian làm bài', exam.durationMinutes + ' phút')}
          ${ExamView.info('Số câu / tổng điểm', `${exam.questions.length} câu / ${exam.totalScore} điểm`)}
          ${ExamView.info('Duyệt lúc', UI.fmtDateTime(exam.approvedAt))}
        </div>
        ${exam.notes ? `<div class="alert alert-info"><i class="bi bi-sticky"></i><div class="msg">${UI.esc(exam.notes)}</div></div>` : ''}

        ${checkSection}
        ${printSection}

        <details class="mt-24">
          <summary style="cursor: pointer; font-weight: 600"><i class="bi bi-list-ol"></i> Xem nội dung đề (${exam.questions.length} câu)</summary>
          <div class="mt-16">${exam.questions.length ? exam.questions.map(ExamView.questionHtml).join('') : '<div class="text-muted">Đề chưa có câu hỏi</div>'}</div>
        </details>

        <div class="section-title"><i class="bi bi-clock-history"></i> Lịch sử xử lý</div>
        <div id="hist-box">${ExamView.historyHtml(history)}</div>`;

      $('btn-validate').addEventListener('click', runValidation);
      if ($('btn-ready')) $('btn-ready').addEventListener('click', markReady);
      if ($('btn-print')) $('btn-print').addEventListener('click', doPrint);
    } catch (err) {
      closeModal('detail-modal');
      UI.error(err.message);
    }
  }

  // ---------- Kiểm tra tính hợp lệ ----------
  async function runValidation() {
    if (busy || !currentExam) return;
    busy = true;
    const btn = $('btn-validate');
    UI.setLoading(btn, true, 'Đang kiểm tra...');
    try {
      const result = await API.post(`/api/printing/${currentExam.id}/validate`);
      renderValidation(result);
      validatedOk = result.isValid;
      if ($('btn-ready')) $('btn-ready').disabled = !validatedOk;
      refreshHistory(currentExam.id); // mỗi lần kiểm tra đều được ghi vào lịch sử
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading(btn, false);
      busy = false;
    }
  }

  // ---------- Xác nhận đủ điều kiện in ----------
  async function markReady() {
    if (busy || !currentExam || !validatedOk) return;
    const ok = await UI.confirm({
      title: 'Xác nhận đủ điều kiện in',
      message: `Xác nhận đề ${currentExam.code} đã kiểm tra hợp lệ và sẵn sàng để in?`,
      confirmText: 'Xác nhận'
    });
    if (!ok) return;

    busy = true;
    const btn = $('btn-ready');
    UI.setLoading(btn, true, 'Đang xử lý...');
    try {
      await API.post(`/api/printing/${currentExam.id}/ready`);
      UI.success('Đề đã sẵn sàng để in');
      busy = false;
      await openDetail(currentExam.id); // tải lại: đề chuyển sang Sẵn sàng in, hiện phần in
      load();
    } catch (err) {
      UI.error(err.message);
      UI.setLoading(btn, false);
      busy = false;
      if (err.status === 409) {
        closeModal('detail-modal');
        load();
      }
    }
  }

  // ---------- In / xuất PDF ----------
  function saveBlob(blob, filename) {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  }

  async function doPrint() {
    if (busy || !currentExam) return;

    const copies = Number($('p-copies').value);
    if (!Number.isInteger(copies) || copies < 1 || copies > 500)
      return UI.error('Số bản phải là số nguyên từ 1 đến 500');
    const type = document.querySelector('input[name="p-type"]:checked').value; // PDF | Print

    // Cửa sổ mới phải được mở NGAY khi bấm nút (trước khi chờ máy chủ),
    // nếu không trình duyệt sẽ coi là cửa sổ quảng cáo và chặn
    let win = null;
    if (type === 'Print') {
      win = window.open('', '_blank');
      if (!win)
        return UI.error(
          'Trình duyệt đang chặn cửa sổ mới. Hãy cho phép cửa sổ bật lên của trang này, hoặc chọn "Tải file PDF".'
        );
      win.document.write('<p style="font-family: sans-serif; padding: 24px">Đang tạo file PDF...</p>');
    }

    busy = true;
    const btn = $('btn-print');
    UI.setLoading(btn, true, 'Đang tạo PDF...');
    try {
      const { blob } = await apiBlob(
        `/api/printing/${currentExam.id}/pdf` + qs({ copies, outputType: type })
      );

      if (type === 'Print') {
        win.location.href = URL.createObjectURL(blob); // mở trình xem PDF, bấm Ctrl + P để in
        UI.success('Đã mở đề ở cửa sổ mới, bấm Ctrl + P để in');
      } else {
        saveBlob(blob, currentExam.code + '.pdf');
        UI.success('Đã xuất file PDF');
      }

      busy = false;
      await openDetail(currentExam.id); // tải lại: lần in đầu đề chuyển sang Đã in, lịch sử có thêm dòng
      load();
    } catch (err) {
      if (win) win.close();
      UI.error(err.message);
      UI.setLoading(btn, false);
      busy = false;
    }
  }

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
    ['f-subject', 'f-period'].forEach((id) => {
      $(id).value = '';
    });
    $('f-status').value = 'Approved';
    load();
  });

  // ---------- Chạy lần đầu ----------
  async function init() {
    try {
      const [depts, subjects, periods] = await Promise.all([
        API.get('/api/departments'),
        API.get('/api/subjects'),
        API.get('/api/exam-periods')
      ]);
      depts.forEach((d) => {
        deptMap[d.id] = d.name;
      });

      $('f-subject').innerHTML =
        '<option value="">Tất cả môn học</option>' +
        subjects
          .map((s) => `<option value="${s.id}">${UI.esc(s.code)} - ${UI.esc(s.name)}</option>`)
          .join('');
      $('f-period').innerHTML =
        '<option value="">Tất cả đợt thi</option>' +
        periods.map((p) => `<option value="${p.id}">${UI.esc(p.name)}</option>`).join('');
      // Khảo thí chỉ thấy đề từ trạng thái Đã duyệt trở đi
      $('f-status').innerHTML =
        '<option value="">Tất cả trạng thái</option>' +
        SHOWN_STATUS.map((k) => `<option value="${k}">${UI.esc(UI.STATUS[k].text)}</option>`).join('');
      $('f-status').value = 'Approved'; // mặc định hiện đề đang chờ kiểm tra

      const query = new URLSearchParams(location.search);
      if ([...$('f-status').options].some((o) => o.value === query.get('status')))
        $('f-status').value = query.get('status');
      await load();
      if (Number(query.get('open'))) openDetail(Number(query.get('open')));
    } catch (err) {
      UI.error(err.message);
      $('rows').innerHTML = errorRow(err.message);
    }
  }

  init();
}
