import { bam, tai, esc } from '../../pages/cong-cu.js';
import { xemBoMa } from './xem-ma-de.js';

export async function moTronMa(phan, lay, daLuu) {
  const { id, questions, thayDoi, ban } = lay();
  if (!id || thayDoi || ban) {
    phan.textContent = 'Hãy bấm Lưu, sau đó mở lại Trộn mã đề để tạo mã cho phiên bản vừa lưu.';
    return;
  }
  const tracNghiem = questions.flatMap((q, i) => q.questionType === 'MultipleChoice' ? [i + 1] : []);
  if (!tracNghiem.length) {
    phan.textContent = 'Chỉ trộn được câu trắc nghiệm. Câu tự luận luôn giữ nguyên vị trí.';
    return;
  }

  const url = '/api/ma-de/' + id;
  const khung = document.createElement('section');
  khung.id = 'cac-ma';
  khung.innerHTML = '<div role="status">Đang tải bộ mã…</div>';
  phan.replaceChildren(khung);
  let danhSach;
  try {
    danhSach = await API.get(url);
  } catch (loi) {
    if (!khung.isConnected) return;
    khung.innerHTML = '<div role="alert"></div><button type="button" class="btn btn-secondary">Thử lại</button>';
    khung.firstChild.textContent = loi.message;
    khung.lastChild.onclick = () => moTronMa(phan, lay, daLuu);
    return;
  }
  if (!khung.isConnected) return;

  khung.innerHTML = `
    <details class="md-config" ${danhSach.length ? '' : 'open'}>
      <summary><i class="bi bi-sliders"></i> Thiết lập trộn mã <i class="bi bi-chevron-down"></i></summary>
      <div class="md-grid">
        <div>
          <div class="md-inputs">
            <label>Mã bắt đầu<input class="form-control" type="number" id="dau" min="1" max="9999" required value="${Number(danhSach[0]?.ma ?? 101)}"></label>
            <label>Số mã đề<input class="form-control" type="number" id="so-ma" min="1" max="50" required value="${danhSach.length || 4}"></label>
          </div>
          <div class="md-range" aria-live="polite"></div>
        </div>
        <div class="md-options">
          <strong>Nội dung cần trộn</strong>
          <label><input type="checkbox" id="tc" checked> Thứ tự câu trắc nghiệm</label>
          <label><input type="checkbox" id="td" checked> Thứ tự các lựa chọn A–D</label>
        </div>
      </div>
      <details class="md-locks">
        <summary><i class="bi bi-lock"></i> Giữ nguyên câu hỏi <span></span><i class="bi bi-chevron-down"></i></summary>
        <p>Chọn số câu để giữ cả vị trí và thứ tự đáp án trong lần trộn này. Câu tự luận luôn được giữ nguyên.</p>
        <div class="md-numbers">${tracNghiem.map((n) => {
          const chu = NoiDung.doc(questions[n - 1].content).chu.slice(0, 120);
          return `<button type="button" title="${esc(chu)}" aria-label="Giữ câu ${n}" aria-pressed="false" data-so="${n}">${n}</button>`;
        }).join('')}</div>
        <button type="button" class="md-clear">Bỏ chọn tất cả</button>
      </details>
      <div class="md-action">
        <span>${tracNghiem.length} câu trắc nghiệm · ${questions.length - tracNghiem.length} câu tự luận giữ nguyên vị trí</span>
        <button type="button" class="btn" id="sinh-ma"></button>
      </div>
      <div class="md-error" role="alert"></div>
    </details>
    <div class="md-result" hidden>
      <div class="md-heading">
        <strong role="status"></strong>
        <button type="button" id="dap-an" class="btn btn-secondary btn-sm">
          <i class="bi bi-file-earmark-excel"></i> Tải đáp án Excel
        </button>
      </div>
      <div class="md-view"></div>
    </div>`;
  const tim = (s) => khung.querySelector(s);
  const dau = tim('#dau');
  const so = tim('#so-ma');
  const loi = tim('.md-error');
  const tao = tim('#sinh-ma');
  const khoa = new Set();
  function capNhat() {
    const hopLe = dau.validity.valid && so.validity.valid;
    const cuoi = dau.valueAsNumber + so.valueAsNumber - 1;
    tim('.md-range').textContent = hopLe
      ? 'Dự kiến tạo mã ' + dau.value + (so.valueAsNumber > 1 ? ' – ' + cuoi : '')
      : 'Mã bắt đầu từ 1 đến 9999. Số mã từ 1 đến 50.';
    tim('.md-locks span').textContent = khoa.size ? 'Đã chọn ' + khoa.size : 'Tùy chọn';
    tim('.md-clear').hidden = !khoa.size;
    loi.textContent = '';
  }
  khung.oninput = capNhat;
  tim('.md-numbers').onclick = (e) => {
    const nut = e.target.closest('[data-so]');
    if (!nut) return;
    const n = Number(nut.dataset.so);
    if (khoa.has(n)) khoa.delete(n);
    else khoa.add(n);
    nut.setAttribute('aria-pressed', String(khoa.has(n)));
    capNhat();
  };
  tim('.md-clear').onclick = () => {
    khoa.clear();
    khung.querySelectorAll('[data-so]').forEach((nut) => nut.setAttribute('aria-pressed', 'false'));
    capNhat();
  };
  function hienKetQua() {
    datNhanTao();
    if (!danhSach.length) return;
    tim('.md-config').open = false;
    tim('.md-result').hidden = false;
    tim('.md-heading strong').textContent = `Bộ mã đã tạo (${danhSach.length})`;
    xemBoMa(tim('.md-view'), id, danhSach);
  }
  function datNhanTao() {
    tao.innerHTML = '<i class="bi bi-shuffle"></i> ' + (danhSach.length ? 'Tạo lại bộ mã' : 'Tạo bộ mã');
  }
  bam('dap-an', () => tai(url + '/dap-an', 'Dap-an.xlsx'));
  bam('sinh-ma', async () => {
    const cau = tim('#tc').checked;
    const dap = tim('#td').checked;
    if (!dau.validity.valid || !so.validity.valid) {
      (!dau.validity.valid ? dau : so).focus();
      return;
    }
    if (!cau && !dap) {
      loi.textContent = 'Chọn ít nhất một nội dung cần trộn.';
      return;
    }
    if (khoa.size === tracNghiem.length) {
      loi.textContent = 'Bỏ chọn ít nhất một câu trắc nghiệm để trộn.';
      return;
    }
    try {
      const phienBan = daLuu().phienBan;
      if (danhSach.length && !(await GiaoDien.xacNhan({
        title: 'Thay bộ mã hiện tại?',
        message: `Bộ ${danhSach.length} mã cũ sẽ được thay bằng ${so.value} mã mới. Hãy tải lại bảng đáp án sau khi trộn.`,
        confirmText: 'Thay bộ mã',
        focusCancel: true,
      }))) return;
      if (!khung.isConnected || daLuu().phienBan !== phienBan) return;
      const dsMoi = Array.from({ length: so.valueAsNumber }, (_, i) => ({ ma: dau.valueAsNumber + i }));
      khung.inert = true;
      tao.textContent = 'Đang trộn…';
      await API.post(url, { phienBan, dau: dau.valueAsNumber, so: so.valueAsNumber, cau, dap, khoa: [...khoa] });
      if (!khung.isConnected) return;
      danhSach = dsMoi;
      hienKetQua();
    } catch (err) {
      loi.textContent = err.message;
    } finally {
      khung.inert = false;
      datNhanTao();
    }
  });
  capNhat();
  hienKetQua();
}

