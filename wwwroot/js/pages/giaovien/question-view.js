import { MC, ESSAY } from './questions.js';

const letter = (j) => String.fromCharCode(65 + j);
// ---------- Vẽ danh sách câu hỏi ----------
const sel = (value, current) => (value === current ? 'selected' : '');

export function questionHtml(q, i, currentType, count) {
  const isMC = q.questionType === MC;
  const locked = currentType !== 'Mixed'; // đề chỉ một loại thì không đổi loại câu được

  let options = '';
  if (isMC) {
    options = q.options
      .map(
        (o, j) => `
      <div class="opt-row ${o.isCorrect ? 'correct' : ''}">
        <input type="radio" name="correct-${i}" data-q="${i}" data-o="${j}" data-field="correct"
               ${o.isCorrect ? 'checked' : ''} title="Chọn làm đáp án đúng">
        <span class="opt-label">${letter(j)}</span>
        <input class="form-control" data-q="${i}" data-o="${j}" data-field="optContent"
               value="${UI.esc(o.content)}" placeholder="Nội dung đáp án ${letter(j)}">
        <button type="button" class="btn-icon" data-act="delopt" data-q="${i}" data-o="${j}" title="Xóa đáp án"
                ${q.options.length <= 2 ? 'disabled style="opacity: .3; cursor: not-allowed"' : ''}><i class="bi bi-x-lg"></i></button>
      </div>`
      )
      .join('');
    options +=
      q.options.length < 6
        ? `<button type="button" class="btn btn-secondary btn-sm" data-act="addopt" data-q="${i}"><i class="bi bi-plus-lg"></i> Thêm đáp án</button>`
        : '';
    options +=
      '<div class="hint">Chọn nút tròn bên trái của đáp án đúng. Mỗi câu có đúng 1 đáp án đúng, tối thiểu 2 và tối đa 6 đáp án.</div>';
  }

  return `
    <div class="q-card" id="q-${i}">
      <div class="q-card-head">
        <button type="button" class="btn-icon" data-fold="${i}" aria-expanded="true" title="Thu gọn câu hỏi"><i class="bi bi-chevron-up"></i></button>
        <span class="q-no">Câu ${i + 1}</span>
        <select class="form-control" data-q="${i}" data-field="questionType" ${locked ? 'disabled' : ''}>
          <option value="MultipleChoice" ${sel(MC, q.questionType)}>Trắc nghiệm</option>
          <option value="Essay" ${sel(ESSAY, q.questionType)}>Tự luận</option>
        </select>
        <select class="form-control" data-q="${i}" data-field="difficulty">
          <option value="Easy" ${sel('Easy', q.difficulty)}>Dễ</option>
          <option value="Medium" ${sel('Medium', q.difficulty)}>Trung bình</option>
          <option value="Hard" ${sel('Hard', q.difficulty)}>Khó</option>
        </select>
        <label class="flex items-center gap-8 text-muted">Điểm
          <input type="number" step="any" min="0" max="100" class="form-control score-input"
                 data-q="${i}" data-field="score" value="${UI.esc(q.score)}">
        </label>
        <span class="ml-auto flex gap-8">
          <button type="button" class="btn-icon" data-act="up" data-q="${i}" title="Chuyển lên" ${i === 0 ? 'disabled style="opacity: .3"' : ''}><i class="bi bi-arrow-up"></i></button>
          <button type="button" class="btn-icon" data-act="down" data-q="${i}" title="Chuyển xuống" ${i === count - 1 ? 'disabled style="opacity: .3"' : ''}><i class="bi bi-arrow-down"></i></button>
          <button type="button" class="btn-icon" data-act="dup" data-q="${i}" title="Nhân đôi câu hỏi"><i class="bi bi-copy"></i></button>
          <button type="button" class="btn-icon" data-act="del" data-q="${i}" title="Xóa câu hỏi" style="color: var(--danger)"><i class="bi bi-trash"></i></button>
        </span>
      </div>
      <div class="question-error"></div><div class="q-card-body">
        <div class="form-group">
          <textarea class="form-control" rows="3" data-q="${i}" data-field="content" placeholder="Nhập nội dung câu hỏi">${UI.esc(q.content)}</textarea>
        </div>
        ${options}
      </div>
    </div>`;
}
