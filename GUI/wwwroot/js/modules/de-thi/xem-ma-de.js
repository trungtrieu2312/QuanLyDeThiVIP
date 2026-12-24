// Giáo viên và trưởng bộ môn dùng cùng một bản xem theo thứ tự đã trộn.
export function xemBoMa(khung, id, danhSach) {
  const ma = danhSach.map((x) => Number(x.ma));
  const chonMa = ma.length <= 4
    ? ma.map((m, i) => `<button type="button" data-ma="${i}" aria-pressed="false">Mã ${m}</button>`).join('')
    : `<select aria-label="Chọn mã đề">${ma.map((m, i) =>
        `<option value="${i}">Mã ${m} · ${i + 1}/${ma.length}</option>`).join('')}</select>`;
  khung.innerHTML = `
    <div class="md-nav">
      <div class="md-codes" role="group" aria-label="Mã đề">
        <button type="button" aria-label="Mã trước"><i class="bi bi-chevron-left"></i></button>
        ${chonMa}
        <button type="button" aria-label="Mã tiếp theo"><i class="bi bi-chevron-right"></i></button>
      </div>
      <div class="md-tools">
        <select aria-label="Đến câu hỏi trong mã đề" disabled><option>Đến câu</option></select>
        <button type="button" class="md-key"></button>
      </div>
    </div>
    <div class="md-pages" tabindex="0" role="region" aria-label="Nội dung mã đề"></div>`;
  const trang = khung.querySelector('.md-pages');
  const nutMa = khung.querySelectorAll('[data-ma]');
  const chon = khung.querySelector('.md-codes select');
  const truoc = khung.querySelector('.md-codes button:first-child');
  const sau = khung.querySelector('.md-codes button:last-child');
  const cau = khung.querySelector('.md-tools select');
  const dapAn = khung.querySelector('.md-key');
  let viTri = 0;
  let luot = 0;

  function datDapAn(an) {
    trang.classList.toggle('hide-key', an);
    dapAn.innerHTML = an ? '<i class="bi bi-eye"></i> Hiện đáp án' : '<i class="bi bi-eye-slash"></i> Ẩn đáp án';
  }
  datDapAn(false);
  dapAn.onclick = () => datDapAn(!trang.classList.contains('hide-key'));
  cau.onchange = () => {
    const muc = trang.children[Number(cau.value)];
    if (muc) trang.scrollTop += muc.getBoundingClientRect().top - trang.getBoundingClientRect().top - 12;
    cau.selectedIndex = 0;
  };
  truoc.onclick = () => hien(viTri - 1);
  sau.onclick = () => hien(viTri + 1);
  if (chon) chon.onchange = () => hien(Number(chon.value));
  nutMa.forEach((nut, i) => { nut.onclick = () => hien(i); });

  async function hien(i) {
    const lan = ++luot;
    viTri = i;
    truoc.disabled = i === 0;
    sau.disabled = i === ma.length - 1;
    if (chon) chon.value = String(i);
    nutMa.forEach((nut, j) => nut.setAttribute('aria-pressed', String(i === j)));
    cau.disabled = true;
    cau.innerHTML = '<option>Đến câu</option>';
    trang.innerHTML = `<div role="status">Đang tải mã ${ma[i]}…</div>`;
    try {
      const de = await API.get(`/api/ma-de/${id}?ma=${ma[i]}`);
      if (luot !== lan || !trang.isConnected) return;
      trang.innerHTML = de.questions.map(HienThiDe.taoHtmlCauHoi).join('');
      trang.scrollTop = 0;
      trang.setAttribute('aria-label', `Mã ${ma[i]} · ${de.questions.length} câu`);
      cau.innerHTML = `<option value="">Đến câu (${de.questions.length})</option>` +
        de.questions.map((q, j) => `<option value="${j}">Câu ${q.orderNo}</option>`).join('');
      cau.disabled = !de.questions.length;
    } catch (loi) {
      if (luot !== lan || !trang.isConnected) return;
      trang.innerHTML = '<div role="alert"></div><button type="button" class="btn btn-secondary">Thử lại</button>';
      trang.firstChild.textContent = loi.message;
      trang.lastChild.onclick = () => hien(i);
    }
  }
  hien(0);
}

export function ganKiemTraMa(goc, id, danhSach) {
  const the = document.createElement('div');
  the.className = 'md-tabs';
  the.innerHTML = `
    <button type="button" aria-pressed="true" aria-controls="dt-body">Đề gốc</button>
    <button type="button" aria-pressed="false" aria-controls="dt-ma">
      <i class="bi bi-shuffle"></i> Kiểm tra bộ mã đề (${danhSach.length})
    </button>`;
  const ma = document.createElement('section');
  ma.className = 'md-view';
  ma.id = 'dt-ma';
  ma.hidden = true;
  goc.before(the);
  goc.after(ma);
  const [nutGoc, nutMa] = the.children;
  function chuyen(xemMa) {
    goc.hidden = xemMa;
    ma.hidden = !xemMa;
    nutGoc.setAttribute('aria-pressed', String(!xemMa));
    nutMa.setAttribute('aria-pressed', String(xemMa));
    if (xemMa && !ma.childElementCount) xemBoMa(ma, id, danhSach);
  }
  nutGoc.onclick = () => chuyen(false);
  nutMa.onclick = () => chuyen(true);
}

