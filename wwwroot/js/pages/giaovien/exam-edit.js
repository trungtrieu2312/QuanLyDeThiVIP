import { stash, discard, recover, overview, showPreview } from './studio.js';
import { MC, ESSAY, toCents, fmt, newQuestion, setType } from './questions.js';
import { questionHtml } from './question-view.js';
import { collect, submitProblems } from './exam-validation.js';

const examId = Number(new URLSearchParams(location.search).get('id')) || null;
const me = Layout.init({
  title: examId ? 'Sửa đề thi' : 'Soạn đề mới',
  roles: ['GiaoVien'],
  active: examId ? '/giaovien/exams.html' : null // sửa đề thì tô sáng mục "Đề thi của tôi"
});
if (me) start();

function start() {
  const $ = (id) => document.getElementById(id);

  let questions = []; // dữ liệu câu hỏi đang soạn
  let currentId = examId; // null = chưa lưu lần nào
  let currentType = 'Mixed';
  let dirty = false; // có thay đổi chưa lưu
  let busy = false;

  function setNotice(type, text) {
    const box = $('notice');
    if (!text) {
      box.innerHTML = '';
      return;
    }
    const icons = {
      error: 'exclamation-circle-fill',
      warning: 'exclamation-triangle-fill',
      info: 'info-circle-fill'
    };
    box.innerHTML = `<div class="alert alert-${type}"><i class="bi bi-${icons[type]}"></i><div class="msg" id="notice-text"></div></div>`;
    $('notice-text').textContent = text; // textContent: không cần escape
    box.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  const folded = new WeakSet();
  function fold(i, closed) {
    const card = $('q-' + i),
      btn = card.querySelector('[data-fold]');
    if (closed) folded.add(questions[i]);
    else folded.delete(questions[i]);
    card.querySelector('.q-card-body').hidden = closed;
    btn.setAttribute('aria-expanded', String(!closed));
    btn.title = closed ? 'Mở câu hỏi' : 'Thu gọn câu hỏi';
    btn.firstElementChild.className = closed ? 'bi bi-chevron-down' : 'bi bi-chevron-up';
  }
  function jumpTo(i) {
    fold(i, false);
    $('q-' + i).scrollIntoView({ block: 'start', behavior: 'smooth' });
    $('q-' + i)
      .querySelector('textarea')
      .focus({ preventScroll: true });
  }
  $('jump').onclick = (e) => {
    if (e.target.dataset.index) jumpTo(+e.target.dataset.index);
  };
  let from = null;
  $('jump').ondragstart = (e) => {
    from = Number(e.target.dataset.index);
    e.dataTransfer.setData('text/plain', String(from));
  };
  $('jump').ondragend = () => {
    from = null;
  };
  $('jump').ondragover = (e) => {
    if (from !== null) e.preventDefault();
  };
  $('jump').ondrop = (e) => {
    e.preventDefault();
    const to = Number(e.target.dataset.index);
    if (from === null || !questions[to] || to === from) return;
    questions.splice(to, 0, questions.splice(from, 1)[0]);
    from = null;
    changed();
    render();
    jumpTo(to);
  };
  $('view-paper').onclick = () => showPreview(questions);
  $('check-paper').onclick = () => {
    setNotice('', '');
    const body = collect(questions);
    if (!body) return;
    const issues = submitProblems(body);
    if (issues.length) setNotice('warning', issues.join('\n'));
    else UI.success('Đề đã đủ thông tin để gửi duyệt');
  };
  function render() {
    $('q-list').innerHTML = questions.length
      ? questions.map((q, i) => questionHtml(q, i, currentType, questions.length)).join('')
      : `<div class="empty"><i class="bi bi-question-circle"></i>Đề chưa có câu hỏi. Bấm nút bên dưới để thêm câu hỏi.</div>`;

    questions.forEach((q, i) => {
      if (folded.has(q)) fold(i, true);
    });
    $('add-mc').classList.toggle('hidden', currentType === ESSAY);
    $('add-essay').classList.toggle('hidden', currentType === MC);
    updateSummary();
    overview(questions);
  }

  function updateSummary() {
    const n = questions.length;
    const sumC = questions.reduce((t, q) => t + toCents(q.score), 0);
    const totalC = toCents($('f-total').value);
    const state = n === 0 ? '' : sumC === totalC ? 'ok' : 'bad';
    const icon =
      state === 'ok' ? 'check-circle-fill' : state === 'bad' ? 'exclamation-circle-fill' : 'dash-circle';

    $('sum-text').innerHTML = `
      <span><i class="bi bi-list-ol"></i> ${n} câu</span>
      <span class="sum ${state}"><i class="bi bi-${icon}"></i> Tổng điểm các câu: ${fmt(sumC)} / ${fmt(totalC)}</span>`;
    $('distribute').classList.toggle('hidden', n === 0);
  }

  // ---------- Sự kiện trong danh sách câu hỏi ----------
  const list = $('q-list');

  // Gõ chữ: chỉ cập nhật dữ liệu, KHÔNG vẽ lại (vẽ lại sẽ mất con trỏ đang gõ)
  list.addEventListener('input', (e) => {
    const t = e.target;
    const q = questions[Number(t.dataset.q)];
    if (!q) return;

    if (t.dataset.field === 'content') q.content = t.value;
    else if (t.dataset.field === 'score') {
      q.score = t.value;
      updateSummary();
    } else if (t.dataset.field === 'optContent') q.options[Number(t.dataset.o)].content = t.value;
  });

  list.addEventListener('change', (e) => {
    const t = e.target;
    const q = questions[Number(t.dataset.q)];
    if (!q) return;

    if (t.dataset.field === 'difficulty') {
      q.difficulty = t.value;
    } else if (t.dataset.field === 'questionType') {
      setType(q, t.value);
      render();
    } else if (t.dataset.field === 'correct') {
      const picked = Number(t.dataset.o);
      q.options.forEach((o, j) => {
        o.isCorrect = j === picked;
      });
      t.closest('.q-card')
        .querySelectorAll('.opt-row')
        .forEach((row, j) => row.classList.toggle('correct', j === picked));
    }
  });

  list.addEventListener('click', async (e) => {
    const toggle = e.target.closest('[data-fold]');
    if (toggle) {
      const i = +toggle.dataset.fold;
      fold(i, !folded.has(questions[i]));
      return;
    }
    const btn = e.target.closest('button[data-act]');
    if (!btn || btn.disabled) return;
    const i = Number(btn.dataset.q);
    const q = questions[i];
    if (!q) return;
    changed();

    switch (btn.dataset.act) {
      case 'up':
        [questions[i - 1], questions[i]] = [questions[i], questions[i - 1]];
        render();
        break;
      case 'down':
        [questions[i + 1], questions[i]] = [questions[i], questions[i + 1]];
        render();
        break;
      case 'dup':
        questions.splice(i + 1, 0, JSON.parse(JSON.stringify(q)));
        render();
        break;
      case 'del': {
        // Câu đã có nội dung thì hỏi lại cho chắc
        if (q.content.trim() || q.options.some((o) => o.content.trim())) {
          const ok = await UI.confirm({
            title: 'Xóa câu hỏi',
            message: `Xóa câu ${i + 1}? Việc này không hoàn tác được.`,
            confirmText: 'Xóa',
            danger: true
          });
          if (!ok) return;
        }
        questions.splice(i, 1);
        render();
        break;
      }
      case 'addopt':
        if (q.options.length < 6) {
          q.options.push({ content: '', isCorrect: false });
          render();
        }
        break;
      case 'delopt':
        if (q.options.length > 2) {
          q.options.splice(Number(btn.dataset.o), 1);
          render();
        }
        break;
    }
  });

  // ---------- Thêm câu hỏi ----------
  function addQuestion(type) {
    questions.push(newQuestion(type));
    changed();
    render();
    const card = $('q-' + (questions.length - 1));
    card.scrollIntoView({ behavior: 'smooth', block: 'center' });
    card.querySelector('textarea').focus({ preventScroll: true });
  }
  $('add-mc').addEventListener('click', () => addQuestion(MC));
  $('add-essay').addEventListener('click', () => addQuestion(ESSAY));

  // ---------- Đổi loại đề ----------
  $('f-type').addEventListener('change', async () => {
    const newType = $('f-type').value;
    const needed = newType === MC ? MC : newType === ESSAY ? ESSAY : null; // null = Kết hợp, loại nào cũng được
    const wrong = needed ? questions.filter((q) => q.questionType !== needed) : [];

    if (wrong.length) {
      const ok = await UI.confirm({
        title: 'Đổi loại đề',
        message: `Có ${wrong.length} câu không đúng loại. Nếu đổi, các câu này sẽ được chuyển sang ${needed === MC ? 'trắc nghiệm' : 'tự luận'}.`,
        confirmText: 'Đổi loại đề'
      });
      if (!ok) {
        $('f-type').value = currentType;
        return;
      }
      wrong.forEach((q) => setType(q, needed));
    }
    currentType = newType;
    render();
  });

  $('f-total').addEventListener('input', updateSummary);

  // ---------- Chia đều điểm ----------
  $('distribute').addEventListener('click', () => {
    const totalC = toCents($('f-total').value);
    const n = questions.length;
    if (!n || totalC <= 0) return UI.error('Hãy nhập tổng điểm của đề trước');

    const base = Math.floor(totalC / n);
    const rest = totalC - base * n; // phần dư dồn vào câu cuối để tổng luôn khớp
    questions.forEach((q, i) => {
      q.score = String((base + (i === n - 1 ? rest : 0)) / 100);
    });
    changed();
    render();
    UI.success('Đã chia đều điểm cho các câu');
  });

  // ---------- Lưu ----------
  // Lần đầu: POST (tạo). Từ lần sau: PUT (sửa). Trả về đề đã lưu, hoặc null nếu lỗi.
  async function save(body) {
    const savedVersion = version,
      oldId = currentId;
    let result;
    if (currentId) {
      result = await API.put(`/api/exams/${currentId}`, body);
    } else {
      result = await API.post('/api/exams', body);
      currentId = result.id;
      history.replaceState(null, '', `?id=${currentId}`); // từ giờ coi như đang sửa đề này
      $('page-title').textContent = 'Sửa đề ' + result.code;
    }
    discard(me, oldId);
    dirty = version !== savedVersion;
    if (dirty && Auth.getUser()?.id === me.id) stash(me, currentId, questions);
    else $('saved').textContent = 'Đã lưu trên máy chủ · ' + new Date().toLocaleTimeString('vi-VN');
    return result;
  }

  $('btn-save').addEventListener('click', async () => {
    if (busy) return;
    setNotice('', '');
    const body = collect(questions);
    if (!body) return;

    busy = true;
    UI.setLoading($('btn-save'), true, 'Đang lưu...');
    try {
      await save(body);
      UI.success(dirty ? 'Đã lưu phiên bản trước. Bạn còn thay đổi mới chưa lưu.' : 'Đã lưu đề thi');
    } catch (err) {
      UI.error(err.message);
    } finally {
      UI.setLoading($('btn-save'), false);
      busy = false;
    }
  });

  $('btn-submit').addEventListener('click', async () => {
    if (busy) return;
    setNotice('', '');
    const body = collect(questions);
    if (!body) return;

    const problems = submitProblems(body);
    if (problems.length) {
      setNotice('error', 'Đề chưa đủ điều kiện gửi duyệt:\n• ' + problems.join('\n• '));
      return;
    }

    const checkedVersion = version;
    const ok = await UI.confirm({
      title: 'Gửi duyệt',
      message: 'Lưu đề và gửi cho Trưởng bộ môn duyệt? Trong lúc chờ duyệt bạn không sửa được đề.',
      confirmText: 'Gửi duyệt'
    });
    if (!ok) return;
    if (version !== checkedVersion || busy) return UI.error('Đề vừa thay đổi. Hãy kiểm tra và gửi lại.');
    $('body').inert = true;
    busy = true;
    UI.setLoading($('btn-submit'), true, 'Đang gửi...');
    try {
      await save(body);
      await API.post(`/api/exams/${currentId}/submit`);
      dirty = false;
      location.href = '/giaovien/exams.html?sent=1';
    } catch (err) {
      // Nếu đã lưu được nhưng gửi lỗi, nội dung vẫn an toàn ở dạng nháp
      $('body').inert = false;
      setNotice('error', err.message);
      UI.setLoading($('btn-submit'), false);
      busy = false;
    }
  });

  // ---------- Cảnh báo khi rời trang mà chưa lưu ----------
  let version = 0,
    timer;
  function flush() {
    if (dirty && Auth.getUser()?.id === me.id) stash(me, currentId, questions);
  }
  function changed() {
    version++;
    dirty = true;
    $('saved').textContent = 'Chưa lưu lên máy chủ';
    clearTimeout(timer);
    timer = setTimeout(flush, 600);
  }
  for (const event of ['input', 'change'])
    $('body').addEventListener(event, () => {
      changed();
      overview(questions);
    });
  window.addEventListener('pagehide', flush);
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) flush();
  });
  window.addEventListener('beforeunload', (e) => {
    if (dirty) {
      flush();
      e.preventDefault();
      e.returnValue = '';
    }
  });

  async function init() {
    try {
      // Lấy lại thông tin mới nhất (Admin có thể vừa đổi bộ môn của bạn)
      const profile = await API.get('/api/auth/me');
      if (!profile.departmentId) {
        $('loading').innerHTML =
          `<div class="alert alert-error"><i class="bi bi-exclamation-circle-fill"></i><div>Tài khoản của bạn chưa thuộc bộ môn nào nên chưa soạn được đề. Hãy liên hệ quản trị viên.</div></div>`;
        return;
      }

      const [subjects, periods, exam] = await Promise.all([
        API.get('/api/subjects' + qs({ departmentId: profile.departmentId, onlyActive: true })),
        API.get('/api/exam-periods'),
        examId ? API.get('/api/exams/' + examId) : Promise.resolve(null)
      ]);

      if (exam && exam.status !== 'Draft' && exam.status !== 'NeedsRevision') {
        const name = (UI.STATUS[exam.status] || { text: exam.status }).text;
        UI.error(`Đề đang ở trạng thái "${name}" nên không thể sửa`);
        setTimeout(() => {
          location.href = '/giaovien/exams.html';
        }, 1500);
        return;
      }

      $('f-subject').innerHTML =
        '<option value="">-- Chọn môn học --</option>' +
        subjects
          .map((s) => `<option value="${s.id}">${UI.esc(s.code)} - ${UI.esc(s.name)}</option>`)
          .join('');

      // Đợt thi: chỉ hiện đợt đang mở (riêng đợt đã đóng mà đề đang dùng thì vẫn giữ)
      const currentPeriod = exam ? exam.examPeriodId : null;
      $('f-period').innerHTML =
        '<option value="">-- Chưa chọn --</option>' +
        periods
          .filter((p) => !p.isClosed || p.id === currentPeriod)
          .map((p) => `<option value="${p.id}">${UI.esc(p.name)}${p.isClosed ? ' (đã đóng)' : ''}</option>`)
          .join('');

      if (exam) {
        $('page-title').textContent = 'Sửa đề ' + exam.code;
        $('page-sub').innerHTML = UI.statusBadge(exam.status);
        $('f-title').value = exam.title;
        $('f-subject').value = String(exam.subjectId);
        $('f-period').value = exam.examPeriodId ? String(exam.examPeriodId) : '';
        $('f-type').value = exam.examType;
        $('f-duration').value = exam.durationMinutes;
        $('f-total').value = exam.totalScore;
        $('f-notes').value = exam.notes || '';
        currentType = exam.examType;

        questions = exam.questions.map((q) => ({
          content: q.content,
          questionType: q.questionType,
          difficulty: q.difficulty,
          score: String(q.score),
          options: q.options.map((o) => ({ content: o.content, isCorrect: o.isCorrect }))
        }));

        if ($('f-subject').value === '') {
          setNotice('warning', 'Môn học trước đây của đề này đã bị ẩn. Hãy chọn môn học khác trước khi lưu.');
        }

        if (exam.status === 'NeedsRevision') {
          $('submit-text').textContent = 'Lưu và gửi lại duyệt';
          const history = await API.get(`/api/exams/${examId}/history`);
          const rejected = [...history].reverse().find((h) => h.action === 'Reject');
          if (rejected) {
            $('revision-box').innerHTML = `
              <div class="alert alert-warning">
                <i class="bi bi-chat-left-text-fill"></i>
                <div>
                  <b>Trưởng bộ môn yêu cầu chỉnh sửa</b> (${UI.esc(rejected.performerName)}, ${UI.fmtDateTime(rejected.createdAt)})
                  <div class="msg mt-8">${UI.esc(rejected.comment || '(không có nhận xét)')}</div>
                </div>
              </div>`;
          }
        }
      }

      const draft = await recover(me, examId);
      if (draft) {
        questions = draft;
        currentType = $('f-type').value;
        dirty = true;
      }
      $('loading').classList.add('hidden');
      $('body').classList.remove('hidden');
      render();
    } catch (err) {
      $('loading').innerHTML =
        `<div class="alert alert-error"><i class="bi bi-exclamation-circle-fill"></i><div>${UI.esc(err.message)}</div></div>`;
      if (examId)
        setTimeout(() => {
          location.href = '/giaovien/exams.html';
        }, 2500);
    }
  }

  init();
}
