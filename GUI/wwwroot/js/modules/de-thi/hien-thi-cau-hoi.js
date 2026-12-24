import { TRAC_NGHIEM, TU_LUAN } from './cau-hoi.js';

const chuCai = (j) => String.fromCharCode(65 + j);
// ---------- Vẽ danh sách câu hỏi ----------
const boChon = (giaTri, hienTai) => (giaTri === hienTai ? 'selected' : '');

export function taoHtmlCauHoi(cauHoi, i, loaiHienTai, soLuong) {
  const laTracNghiem = cauHoi.questionType === TRAC_NGHIEM;
  const daKhoa = loaiHienTai !== 'Mixed'; // đề chỉ một loại thì không đổi loại câu được

  let tuyChon = '';
  if (laTracNghiem) {
    tuyChon = cauHoi.options
      .map(
        (dapAn, j) => `
      <div class="opt-row ${dapAn.isCorrect ? 'correct' : ''}">
        <input type="radio" name="correct-${i}" data-q="${i}" data-o="${j}" data-field="correct"
               ${dapAn.isCorrect ? 'checked' : ''} title="Chọn làm đáp án đúng">
        <span class="opt-label">${chuCai(j)}</span>
        ${oSoan(dapAn.content, i, j)}
        <button type="button" class="btn-icon" data-act="delopt" data-q="${i}" data-o="${j}" title="Xóa đáp án"
                ${cauHoi.options.length <= 2 ? 'disabled style="opacity: .3; cursor: not-allowed"' : ''}><i class="bi bi-x-lg"></i></button>
      </div>`,
      )
      .join('');
    tuyChon +=
      cauHoi.options.length < 4
        ? `<button type="button" class="btn btn-secondary btn-sm" data-act="addopt" data-q="${i}"><i class="bi bi-plus-lg"></i> Thêm đáp án</button>`
        : '';
    tuyChon +=
      '<div class="hint">Chọn nút tròn bên trái của đáp án đúng. Mỗi câu có đúng 1 đáp án đúng, tối thiểu 2 và tối đa 4 đáp án (A–D).</div>';
  }

  return `
    <div class="q-card" id="q-${i}">
      <div class="q-card-head">
        <button type="button" class="btn-icon" data-fold="${i}" aria-expanded="true" title="Thu gọn câu hỏi"><i class="bi bi-chevron-up"></i></button>
        <span class="q-no">Câu ${i + 1}</span>
        <select class="form-control" data-q="${i}" data-field="questionType" ${daKhoa ? 'disabled' : ''}>
          <option value="MultipleChoice" ${boChon(TRAC_NGHIEM, cauHoi.questionType)}>Trắc nghiệm</option>
          <option value="Essay" ${boChon(TU_LUAN, cauHoi.questionType)}>Tự luận</option>
        </select>
        <select class="form-control" data-q="${i}" data-field="difficulty">
          <option value="Easy" ${boChon('Easy', cauHoi.difficulty)}>Dễ</option>
          <option value="Medium" ${boChon('Medium', cauHoi.difficulty)}>Trung bình</option>
          <option value="Hard" ${boChon('Hard', cauHoi.difficulty)}>Khó</option>
        </select>
        <label class="flex items-center gap-8 text-muted">Điểm
          <input type="number" step="any" min="0" max="100" class="form-control score-input"
                 data-q="${i}" data-field="score" value="${GiaoDien.maHoaHtml(cauHoi.score)}">
        </label>
        <span class="ml-auto flex gap-8">
          <button type="button" class="btn-icon" data-act="up" data-q="${i}" title="Chuyển lên" ${i === 0 ? 'disabled style="opacity: .3"' : ''}><i class="bi bi-arrow-up"></i></button>
          <button type="button" class="btn-icon" data-act="down" data-q="${i}" title="Chuyển xuống" ${i === soLuong - 1 ? 'disabled style="opacity: .3"' : ''}><i class="bi bi-arrow-down"></i></button>
          <button type="button" class="btn-icon" data-act="dup" data-q="${i}" title="Nhân đôi câu hỏi"><i class="bi bi-copy"></i></button>
          <button type="button" class="btn-icon" data-act="del" data-q="${i}" title="Xóa câu hỏi" style="color: var(--danger)"><i class="bi bi-trash"></i></button>
        </span>
      </div>
      <div class="question-error"></div><div class="q-card-body">
        <div class="form-group">
          ${oSoan(cauHoi.content, i)}
        </div>
        ${laTracNghiem ? tuyChon : `
          <label class="cham-tu-luan">
            <strong>Đáp án và hướng dẫn chấm</strong>
            <textarea class="form-control" rows="4" maxlength="10000" data-q="${i}" data-field="huongDanCham"
              placeholder="Nhập các ý cần đạt và số điểm từng ý…">${GiaoDien.maHoaHtml(cauHoi.huongDanCham || '')}</textarea>
            <small>Bắt buộc khi gửi duyệt. Không in trên đề thi.</small>
          </label>`}
      </div>
    </div>`;
}

function oSoan(noiDung, i, j) {
  const dapAn = j !== undefined;
  const viTri = `data-q="${i}" ${dapAn ? 'data-o="' + j + '"' : ''}`;
  const ten = dapAn ? 'Đáp án ' + chuCai(j) : 'Câu hỏi';
  const o = NoiDung.laNangCao(noiDung)
    ? `<div class="ban-soan">${NoiDung.hien(noiDung)}</div>`
    : dapAn
      ? `<input class="form-control" ${viTri} data-field="optContent" value="${GiaoDien.maHoaHtml(noiDung)}" placeholder="Nội dung đáp án ${chuCai(j)}">`
      : `<textarea class="form-control" rows="3" ${viTri} data-field="content" placeholder="Nhập nội dung câu hỏi">${GiaoDien.maHoaHtml(noiDung)}</textarea>`;
  return `<div class="o-soan">${o}<button type="button" data-soan ${viTri} title="Soạn nâng cao · ${ten}" aria-label="Soạn nâng cao · ${ten}"><i class="bi bi-pencil-square"></i>${dapAn ? '' : ' Soạn nâng cao'}</button></div>`;
}
