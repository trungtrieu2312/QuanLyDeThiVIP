// Giả lập giấy trắng để xem trước cả khi đang dùng giao diện tối.
const mauCongThuc = [
  ['Phân số', String.raw`\frac{a}{b}`],
  ['Căn bậc hai', String.raw`\sqrt{x}`],
  ['Lũy thừa', 'x^{2}'],
  ['Tích phân', String.raw`\int_0^1 x^2\,dx`],
  ['Tổng', String.raw`\sum_{i=1}^{n} i`],
  ['Giới hạn', String.raw`\lim_{x \to 0} \frac{\sin x}{x}`],
  ['Ma trận', String.raw`\begin{pmatrix}a & b \\ c & d\end{pmatrix}`],
];

async function nenAnh(tep) {
  if (!['image/jpeg', 'image/png'].includes(tep.type) || tep.size > 8 * 1024 * 1024)
    throw Error('Chọn ảnh PNG hoặc JPEG tối đa 8 MB.');
  const anh = await createImageBitmap(tep);
  const tiLe = Math.min(1, 1200 / Math.max(anh.width, anh.height));
  const nen = document.createElement('canvas');
  nen.width = Math.max(1, Math.round(anh.width * tiLe));
  nen.height = Math.max(1, Math.round(anh.height * tiLe));
  const but = nen.getContext('2d');
  but.fillStyle = 'white';
  but.fillRect(0, 0, nen.width, nen.height);
  but.drawImage(anh, 0, 0, nen.width, nen.height);
  anh.close();
  for (const chatLuong of [0.91, 0.8, 0.65, 0.48]) {
    const duLieu = nen.toDataURL('image/jpeg', chatLuong);
    if (duLieu.length <= 600000) return duLieu;
  }
  throw Error('Ảnh quá lớn sau khi nén. Hãy cắt bớt phần thừa.');
}

export function moSoan(muc, tieuDe, apDung) {
  const { chu, anh } = NoiDung.doc(muc.content);
  const khung = document.createElement('dialog');
  khung.className = 'soan-nang-cao';
  khung.setAttribute('aria-labelledby', 'ten-vung-soan');
  khung.innerHTML = `
 <header><h3 id="ten-vung-soan"></h3><button class="btn-icon" aria-label="Đóng" data-dong><i class="bi bi-x-lg"></i></button></header>
 <div class="cong-cu">
 <button data-dau="**" title="In đậm"><b>B</b></button><button data-dau="*" title="In nghiêng"><i>I</i></button>
 <button data-dau="++" title="Gạch chân"><u>U</u></button><button data-dau="^" title="Chỉ số trên">x<sup>2</sup></button><button data-dau="~" title="Chỉ số dưới">x<sub>2</sub></button>
 <button data-anh><i class="bi bi-image"></i> Ảnh</button><input hidden type="file" accept="image/png,image/jpeg">
 <button data-toan>∑ Công thức</button>
 <select aria-label="Chèn công thức mẫu"><option value="">Mẫu LaTeX</option></select>
 </div>
 <div class="hai-cot">
 <label>Nội dung<textarea maxlength="24000" placeholder="Nhập nội dung hoặc dán ảnh tại đây" autofocus></textarea></label>
 <div><b>Xem trước</b><article></article></div>
 </div>
 <footer><small role="status">Bôi đen chữ để định dạng. Chọn mẫu rồi thay số hoặc gõ LaTeX giữa \\( và \\). Ảnh PNG, JPEG tối đa 8 MB.</small>
 <button class="btn btn-secondary" data-dong>Hủy</button><button class="btn" data-luu>Áp dụng</button></footer>`;
  const tim = (s) => khung.querySelector(s);
  mauCongThuc.forEach(([ten], i) => tim('select').add(new Option(ten, i)));
  const o = tim('textarea'),
    xem = tim('article'),
    luu = tim('[data-luu]'),
    bao = tim('small'),
    goiY = bao.textContent;
  tim('h3').textContent = tieuDe;
  o.value = chu;
  let dangTai = false;
  function capNhat() {
    xem.innerHTML = NoiDung.hien(NoiDung.goi(o.value, anh));
    const loi = !!xem.querySelector('.loi-soan');
    luu.disabled = dangTai || loi || !o.value.trim() || o.value.length > 24000;
    bao.textContent = dangTai
      ? 'Đang tối ưu ảnh…'
      : loi
        ? 'Kiểm tra ký hiệu ảnh và cú pháp LaTeX.'
        : o.value.length > 24000
          ? 'Tối đa 24.000 ký tự.'
          : goiY;
  }
  o.oninput = capNhat;
  function chen(chu, truoc = '', sau = '') {
    const viTri = o.selectionStart;
    o.setRangeText(truoc + chu + sau, o.selectionStart, o.selectionEnd, 'end');
    o.focus();
    if (truoc) o.setSelectionRange(viTri + truoc.length, viTri + truoc.length + chu.length);
    capNhat();
  }
  const chon = () => o.value.slice(o.selectionStart, o.selectionEnd);
  khung
    .querySelectorAll('[data-dau]')
    .forEach((nut) => (nut.onclick = () => chen(chon() || 'Văn bản', nut.dataset.dau, nut.dataset.dau)));
  const toan = (s) => chen(s, '\\(', '\\)');
  tim('[data-toan]').onclick = () => toan(chon() || 'x^2 + y^2 = z^2');
  tim('select').onchange = (e) => {
    if (!e.target.value) return;
    toan(mauCongThuc[Number(e.target.value)][1]);
    e.target.value = '';
  };
  async function themAnh(tep) {
    if (!tep || dangTai) return;
    dangTai = true;
    capNhat();
    try {
      const duLieu = await nenAnh(tep);
      anh.push(duLieu);
      dangTai = false;
      chen('[ảnh:' + anh.length + ']');
    } catch (loi) {
      dangTai = false;
      capNhat();
      bao.textContent = loi instanceof DOMException ? 'Không đọc được ảnh.' : loi.message;
    }
  }
  tim('[data-anh]').onclick = () => tim('input').click();
  tim('input').onchange = (e) => {
    themAnh(e.target.files[0]);
    e.target.value = '';
  };
  o.onpaste = (e) => {
    const tep = e.clipboardData.files[0];
    if (tep) {
      e.preventDefault();
      themAnh(tep);
    }
  };
  luu.onclick = () => {
    // Chỉ lưu hình còn được tham chiếu, đánh số lại khi đã xóa hình.
    const dung = [];
    const moi = o.value.trim().replace(/\[ảnh:(\d+)\]/gu, (_, so) => {
      const tep = anh[Number(so) - 1];
      if (!dung.includes(tep)) dung.push(tep);
      return '[ảnh:' + (dung.indexOf(tep) + 1) + ']';
    });
    const noiDung =
      dung.length === 0 && !/[~^*+\\\n]/.test(moi) && !NoiDung.laNangCao(moi) ? moi : NoiDung.goi(moi, dung);
    if (!apDung(noiDung)) {
      bao.textContent = 'Nội dung cả đề vượt 3 MB. Hãy giảm kích thước ảnh.';
      return;
    }
    khung.close();
  };
  function huy(e) {
    e.preventDefault();
    if (o.value === chu || confirm('Bỏ phần nội dung chưa áp dụng?')) khung.close();
  }
  const canhBao = (e) => {
    if (o.value !== chu) {
      e.preventDefault();
      e.returnValue = '';
    }
  };
  khung.oncancel = huy;
  khung.querySelectorAll('[data-dong]').forEach((nut) => (nut.onclick = huy));
  window.addEventListener('beforeunload', canhBao);
  khung.onclose = () => {
    window.removeEventListener('beforeunload', canhBao);
    khung.remove();
  };
  document.body.append(khung);
  capNhat();
  khung.showModal();
}
