const MC = 'MultipleChoice';
const ESSAY = 'Essay';
const toCents = (v) => {
  const x = Number(v);
  return Number.isFinite(x) ? Math.round(x * 100) : 0;
};
const fmt = (cents) => (cents / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 });
const maxTwoDecimals = (x) => Math.abs(x * 100 - Math.round(x * 100)) < 1e-6;

const blankOptions = () => [0, 1, 2, 3].map(() => ({ content: '', isCorrect: false }));
const newQuestion = (type) => ({
  content: '',
  questionType: type,
  difficulty: 'Medium',
  score: '1',
  options: type === MC ? blankOptions() : []
});

// Đổi loại câu: giữ lại đáp án cũ để nếu đổi ngược lại thì không mất
function setType(q, type) {
  if (q.questionType === type) return;
  if (type === ESSAY) {
    q._opts = q.options;
    q.options = [];
  } else q.options = q._opts && q._opts.length ? q._opts : blankOptions();
  q.questionType = type;
}

export { MC, ESSAY, toCents, fmt, maxTwoDecimals, newQuestion, setType };
