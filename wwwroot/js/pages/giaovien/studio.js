import { MC, maxTwoDecimals } from './questions.js';
const $ = (id) => document.getElementById(id);
const fields = ['title', 'subject', 'period', 'duration', 'total', 'notes', 'type'];
const key = (user, id) => `exam-draft:${user.id}:${id || 'new'}`;
export function stash(user, id, questions) {
  const data = Object.fromEntries(fields.map((f) => [f, $('f-' + f).value]));
  try {
    sessionStorage.setItem(key(user, id), JSON.stringify({ data, questions, time: Date.now() }));
    $('saved').textContent = 'Nháp trong tab · ' + new Date().toLocaleTimeString('vi-VN');
  } catch {
    $('saved').textContent = 'Không thể lưu trong tab. Hãy bấm Lưu.';
  }
}
export function discard(user, id) {
  sessionStorage.removeItem(key(user, id));
}
export async function recover(user, id) {
  const draft = sessionStorage.getItem(key(user, id));
  if (!draft) return;
  const { data, questions, time } = JSON.parse(draft);
  const ok = await UI.confirm({
    explicit: true,
    title: 'Khôi phục bản nháp?',
    message: `Có bản nháp trong tab này từ ${UI.fmtDateTime(time)}. Khôi phục để tiếp tục soạn? Hãy kiểm tra nội dung trước khi lưu lên máy chủ.`,
    confirmText: 'Khôi phục',
    cancelText: 'Bỏ bản nháp'
  });
  if (!ok) {
    discard(user, id);
    return;
  }
  fields.forEach((f) => ($('f-' + f).value = data[f]));
  $('saved').textContent = 'Đã khôi phục · Chưa lưu lên máy chủ';
  return questions;
}
export function check(q) {
  if (!q.content.trim()) return 'Thiếu nội dung';
  if (
    !q.score.toString().trim() ||
    !Number.isFinite(+q.score) ||
    q.score < 0 ||
    q.score > 100 ||
    !maxTwoDecimals(+q.score)
  )
    return 'Điểm không hợp lệ';
  if (q.questionType === MC) {
    if (q.options.length < 2 || q.options.some((o) => !o.content.trim())) return 'Chưa đủ đáp án';
    if (q.options.filter((o) => o.isCorrect).length !== 1) return 'Chưa chọn đáp án đúng';
  }
  return '';
}
export function overview(questions) {
  const errors = questions.map(check);
  const n = errors.length,
    done = errors.filter((x) => !x).length;
  $('complete').textContent = `${done}/${n} câu hoàn thành`;
  $('progress').value = n ? done / n : 0;
  $('minutes').textContent = ($('f-duration').value || '—') + ' phút';
  $('jump').innerHTML = errors
    .map(
      (reason, i) =>
        `<button type="button" data-index="${i}" draggable="true" class="${reason ? 'missing' : 'done'}" title="Câu ${i + 1} · ${reason || 'Hoàn thành'}">${i + 1}</button>`
    )
    .join('');
  errors.forEach((err, i) => {
    const hint = $('q-' + i)?.querySelector('.question-error');
    if (hint) hint.textContent = err;
  });
}
export function showPreview(questions) {
  const dialog = $('preview');
  dialog.querySelector('article').innerHTML = `<h2>${UI.esc($('f-title').value || 'Đề chưa đặt tên')}</h2>
 <p>${UI.esc($('f-subject').selectedOptions[0]?.text)} · ${UI.esc($('f-duration').value)} phút · ${UI.esc($('f-total').value)} điểm</p>
 <p class="q-content">${UI.esc($('f-notes').value)}</p>
 ${questions.map((q, i) => `<section class="q-item"><b>Câu ${i + 1} (${UI.esc(q.score)} điểm)</b><p class="q-content">${UI.esc(q.content)}</p>${q.options.map((o, j) => `<p>${String.fromCharCode(65 + j)}. ${UI.esc(o.content)}</p>`).join('')}</section>`).join('') || 'Chưa có câu hỏi.'}`;
  dialog.showModal();
}
