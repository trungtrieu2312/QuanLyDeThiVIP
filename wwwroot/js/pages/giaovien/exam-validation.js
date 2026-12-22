import { MC, toCents, fmt, maxTwoDecimals } from './questions.js';

const $ = (id) => document.getElementById(id);

// ---------- Kiểm tra dữ liệu trước khi lưu (khớp với quy tắc của server) ----------
function fail(message, elementId) {
  UI.error(message);
  const el = $(elementId);
  if (el) {
    el.querySelector('[data-fold][aria-expanded="false"]')?.click();
    if (el.matches('input,select')) UI.fieldError(elementId, message);
    el.scrollIntoView({ behavior: 'smooth', block: 'center' });
    const focusable = el.matches('input, textarea, select') ? el : el.querySelector('textarea, input');
    if (focusable) focusable.focus({ preventScroll: true });
  }
  return null;
}

export function collect(questions) {
  const title = $('f-title').value.trim();
  if (!title) return fail('Vui lòng nhập tiêu đề đề thi', 'f-title');

  const subjectId = Number($('f-subject').value);
  if (!subjectId) return fail('Vui lòng chọn môn học', 'f-subject');

  const duration = Number($('f-duration').value);
  if (!Number.isInteger(duration) || duration < 1 || duration > 600)
    return fail('Thời gian làm bài phải là số nguyên từ 1 đến 600 phút', 'f-duration');

  const total = Number($('f-total').value);
  if (!(total >= 0.01 && total <= 999) || !maxTwoDecimals(total))
    return fail('Tổng điểm phải từ 0,01 đến 999 và tối đa 2 chữ số thập phân', 'f-total');

  for (let i = 0; i < questions.length; i++) {
    const q = questions[i];
    const no = i + 1;
    const id = 'q-' + i;

    if (!q.content.trim()) return fail(`Câu ${no}: chưa nhập nội dung câu hỏi`, id);

    const score = Number(q.score);
    if (q.score === '' || !Number.isFinite(score) || score < 0 || score > 100 || !maxTwoDecimals(score))
      return fail(`Câu ${no}: điểm phải từ 0 đến 100 và tối đa 2 chữ số thập phân`, id);

    if (q.questionType === MC && q.options.some((o) => !o.content.trim()))
      return fail(`Câu ${no}: có đáp án chưa nhập nội dung (hãy điền hoặc xóa đáp án đó)`, id);
  }

  const periodValue = $('f-period').value;
  return {
    title,
    subjectId,
    examPeriodId: periodValue ? Number(periodValue) : null,
    examType: $('f-type').value,
    durationMinutes: duration,
    totalScore: total,
    notes: $('f-notes').value.trim() || null,
    questions: questions.map((q) => ({
      content: q.content.trim(),
      questionType: q.questionType,
      difficulty: q.difficulty,
      score: Number(q.score),
      options:
        q.questionType === MC
          ? q.options.map((o) => ({ content: o.content.trim(), isCorrect: o.isCorrect }))
          : []
    }))
  };
}

// Điều kiện RIÊNG để gửi duyệt (lưu nháp thì không cần). Trả về danh sách lỗi.
export function submitProblems(body) {
  const { questions } = body;
  const errors = [];
  if (!body.examPeriodId) errors.push('Chưa chọn đợt thi (Khảo thí không in được đề thiếu đợt thi)');
  if (body.questions.length === 0) errors.push('Đề chưa có câu hỏi nào');

  questions.forEach((q, i) => {
    if (q.questionType !== MC) return;
    if (q.options.length < 2) errors.push(`Câu ${i + 1}: cần ít nhất 2 đáp án`);
    if (q.options.filter((o) => o.isCorrect).length !== 1)
      errors.push(`Câu ${i + 1}: phải chọn đúng 1 đáp án đúng`);
  });

  const sumC = questions.reduce((t, q) => t + toCents(q.score), 0);
  if (questions.length && sumC !== toCents(body.totalScore))
    errors.push(`Tổng điểm các câu (${fmt(sumC)}) khác tổng điểm của đề (${fmt(toCents(body.totalScore))})`);
  return errors;
}
