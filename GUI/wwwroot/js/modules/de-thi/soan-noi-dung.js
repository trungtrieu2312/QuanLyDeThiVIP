import { ganCongThuc } from './cong-thuc.js';

async function nenAnh(tep) {
  if (!['image/jpeg', 'image/png'].includes(tep.type) || tep.size > 8 * 1024 * 1024)
    throw Error('Chọn ảnh PNG hoặc JPEG tối đa 8 MB.');
  const anh = await createImageBitmap(tep);
  const nen = document.createElement('canvas');
  try {
    const dai = Math.max(anh.width, anh.height),
      ngan = Math.min(anh.width, anh.height);
    if (ngan < 8 || dai > 10000 || dai * ngan > 32000000 || dai > 30 * ngan)
      throw Error('Ảnh cần có mỗi cạnh từ 8 đến 10.000 px, tối đa 32 triệu điểm ảnh và tỷ lệ không quá 30:1.');
    const tiLe = Math.min(1, 1200 / dai);
    nen.width = Math.round(anh.width * tiLe);
    nen.height = Math.round(anh.height * tiLe);
    const but = nen.getContext('2d');
    but.fillStyle = 'white';
    but.fillRect(0, 0, nen.width, nen.height);
    but.drawImage(anh, 0, 0, nen.width, nen.height);
  } finally {
    anh.close();
  }
  for (const chatLuong of [0.91, 0.8, 0.65, 0.48]) {
    const duLieu = nen.toDataURL('image/jpeg', chatLuong);
    if (duLieu.length <= 600000) return duLieu;
  }
  throw Error('Ảnh quá lớn sau khi nén. Hãy cắt bớt phần thừa.');
}

export function moSoan(muc, tieuDe, apDung) {
  const { chu, anh } = NoiDung.doc(muc.content);
  const anhCu = anh.slice();
  const khung = document.createElement('dialog');
  khung.className = 'soan-nang-cao';
  khung.setAttribute('aria-labelledby', 'ten-vung-soan');
  khung.innerHTML = `
 <header><div><i class="bi bi-pencil-square"></i><h3 id="ten-vung-soan"></h3></div><button class="btn-icon" aria-label="Đóng" data-dong><i class="bi bi-x-lg"></i></button></header>
 <div class="thanh-soan">
   <div role="group" aria-label="Định dạng chữ">
    <button data-dau="**" aria-label="In đậm" title="In đậm"><b>B</b></button>
    <button data-dau="*" aria-label="In nghiêng" title="In nghiêng"><i>I</i></button>
    <button data-dau="++" aria-label="Gạch chân" title="Gạch chân"><u>U</u></button>
   </div>
   <div role="group" aria-label="Chỉ số">
    <button data-dau="^" aria-label="Chỉ số trên" title="Chỉ số trên">x<sup>2</sup></button>
    <button data-dau="~" aria-label="Chỉ số dưới" title="Chỉ số dưới">x<sub>2</sub></button>
   </div>
   <div role="group" aria-label="Chèn đối tượng">
    <button data-anh title="PNG hoặc JPEG tối đa 8 MB"><i class="bi bi-image"></i> Ảnh</button>
    <input hidden type="file" accept="image/png,image/jpeg">
    <button data-toan title="Tạo hoặc sửa công thức tại con trỏ">∑ Công thức</button>
    <button data-mau-nhanh aria-expanded="false" aria-controls="mau-toan">Mẫu LaTeX <i class="bi bi-chevron-down"></i></button>
    <div id="mau-toan" class="bang-mau cac-mau" hidden></div>
   </div>
 </div>
 <div class="ky-hieu" role="group" aria-label="Ký hiệu nhanh"><span>Ký hiệu nhanh</span>
 ${[...'≤≥≠≈∞παβ⇒⇔±×÷°'].map((x) => '<button>' + x + '</button>').join('')}</div>
 <div class="hai-cot">
   <div><div class="nhan-soan"><label for="o-soan-de">Nội dung</label><small data-dem></small></div>
     <textarea id="o-soan-de" maxlength="24000" placeholder="Nhập nội dung hoặc dán ảnh tại đây" autofocus></textarea>
   </div>
   <div><div class="nhan-soan"><b><i class="bi bi-eye"></i> Xem trước</b><small data-trang-thai></small></div>
     <article aria-label="Xem trước" tabindex="0"></article>
   </div>
 </div>
 <div class="danh-sach-anh"></div>
 <footer><small role="status">Chọn chữ để định dạng hoặc nhấn Ctrl + V để dán ảnh PNG, JPEG tối đa 8 MB.</small>
 <button class="btn btn-secondary" data-dong>Hủy</button><button class="btn" data-luu><i class="bi bi-check-lg"></i> Áp dụng</button></footer>`;
  const tim = (s) => khung.querySelector(s);
  const o = tim('textarea'),
    xem = tim('article'),
    luu = tim('[data-luu]'),
    bao = tim('[role=status]'),
    goiY = bao.textContent;
  const ds = tim('.danh-sach-anh'),
    tep = tim('input'),
    trangThai = tim('[data-trang-thai]');
  tim('h3').textContent = tieuDe;
  o.value = chu;
  let dangTai = false,
    hen,
    thay = null;
  const viTriAnh = () => [...o.value.matchAll(/\[ảnh:(\d+)\]/gu)];
  function baoLoi(chu) {
    bao.textContent = chu;
    bao.classList.toggle('canh-bao', !!chu && chu !== goiY);
  }
  function dongBo() {
    if (o.getAttribute('aria-invalid') === 'true') return;
    const doDai = o.scrollHeight - o.clientHeight;
    xem.scrollTop = doDai > 0 ? (o.scrollTop / doDai) * (xem.scrollHeight - xem.clientHeight) : 0;
  }
  o.onscroll = dongBo;
  xem.addEventListener('load', dongBo, true);
  function danhSachAnh(viTri) {
    const soAnh = [...new Set(viTri.map((m) => Number(m[1])))];
    ds.replaceChildren();
    for (const so of soAnh.slice(0, 12)) {
      const dong = document.createElement('div');
      dong.innerHTML = `<b>Ảnh ${so}</b><button data-thay>Thay</button><button data-xoa>Xóa</button>`;
      if (anh[so - 1]) {
        const hinh = new Image();
        hinh.src = anh[so - 1];
        hinh.alt = '';
        dong.prepend(hinh);
      }
      const nut = dong.querySelector('[data-thay]');
      nut.disabled = !anh[so - 1] || dangTai;
      nut.onclick = () => {
        thay = so - 1;
        tep.click();
      };
      dong.querySelector('[data-xoa]').onclick = () => {
        o.value = o.value.replace(/\[ảnh:(\d+)\]/gu, (m, n) => (Number(n) === so ? '' : m));
        capNhat();
        o.focus();
      };
      ds.append(dong);
    }
  }
  function capNhat() {
    clearTimeout(hen);
    const kho = document.createElement('template');
    const giaTri = o.value;
    tim('[data-dem]').textContent = giaTri.length.toLocaleString('vi-VN') + ' / 24.000';
    const viTri = viTriAnh();
    danhSachAnh(viTri);
    let loi = '';
    if (giaTri.length > 24000) loi = 'Nội dung tối đa 24.000 ký tự.';
    else if (viTri.some((m) => !anh[Number(m[1]) - 1]))
      loi = 'Không tìm thấy ảnh. Hãy xóa ký hiệu ảnh bị thiếu hoặc chèn lại ảnh.';
    else if (viTri.length > 12) loi = 'Mỗi nội dung được chèn tối đa 12 ảnh.';
    else {
      kho.innerHTML = NoiDung.hien(NoiDung.goi(giaTri, anh));
      if (kho.content.querySelector('.loi-soan'))
        loi = 'Kiểm tra dấu \\( … \\), cú pháp LaTeX hoặc số thứ tự ảnh.';
    }
    // Không thay bản xem gần nhất bằng thông báo lỗi khi công thức đang viết dở.
    o.setAttribute('aria-invalid', String(!!loi));
    if (!loi) {
      xem.replaceChildren(kho.content);
      dongBo();
    }
    trangThai.textContent = loi ? 'Bản hợp lệ gần nhất' : '';

    luu.disabled = dangTai || !!loi || !giaTri.trim();
    baoLoi(loi || goiY);
  }
  o.oninput = () => {
    luu.disabled = true;
    clearTimeout(hen);
    hen = setTimeout(capNhat, 180);
  };
  function chen(chu, dau = chu.length, doDai = 0) {
    const i = o.selectionStart;
    o.setRangeText(chu, i, o.selectionEnd, 'end');
    o.focus();
    o.setSelectionRange(i + dau, i + dau + doDai);
    capNhat();
  }
  ganCongThuc(khung, o, chen);
  tim('.ky-hieu').onclick = (e) => {
    if (e.target.matches('button')) chen(e.target.textContent);
  };
  async function themAnh(t, viTri = null) {
    if (!t || dangTai) return;
    if (viTri === null && viTriAnh().length >= 12) return baoLoi('Mỗi nội dung được chèn tối đa 12 ảnh.');
    clearTimeout(hen);
    dangTai = true;
    luu.disabled = true;
    o.readOnly = true;
    const nhom = khung.querySelectorAll('.thanh-soan,.ky-hieu,.danh-sach-anh');
    nhom.forEach((n) => (n.inert = true));
    bao.textContent = 'Đang tối ưu ảnh…';
    let loi;
    try {
      const duLieu = await nenAnh(t);
      if (!khung.open) return;
      if (viTri === null) {
        anh.push(duLieu);
        o.setRangeText('[ảnh:' + anh.length + ']', o.selectionStart, o.selectionEnd, 'end');
      } else anh[viTri] = duLieu;
    } catch (e) {
      loi = e instanceof DOMException ? 'Không đọc được ảnh.' : e.message;
    } finally {
      dangTai = false;
      o.readOnly = false;
      nhom.forEach((n) => (n.inert = false));
      if (khung.open) {
        capNhat();
        if (loi) baoLoi(loi);
        o.focus();
      }
    }
  }
  tim('[data-anh]').onclick = () => {
    thay = null;
    tep.click();
  };
  tep.onchange = () => {
    themAnh(tep.files[0], thay);
    tep.value = '';
    thay = null;
  };
  o.onpaste = (e) => {
    const hinh = e.clipboardData.files[0];
    if (hinh) {
      e.preventDefault();
      themAnh(hinh);
    }
  };
  luu.onclick = () => {
    // Chỉ lưu hình còn được tham chiếu, đánh số lại khi đã xóa hình.
    const dung = [];
    const moi = o.value.trim().replace(/\[ảnh:(\d+)\]/gu, (_, so) => {
      const hinh = anh[Number(so) - 1];
      if (!dung.includes(hinh)) dung.push(hinh);
      return '[ảnh:' + (dung.indexOf(hinh) + 1) + ']';
    });
    const noiDung =
      dung.length === 0 && !/[~^*+\\\n]/.test(moi) && !NoiDung.laNangCao(moi) ? moi : NoiDung.goi(moi, dung);
    if (!apDung(noiDung)) return baoLoi('Nội dung cả đề vượt 3 MB. Hãy giảm kích thước ảnh.');
    khung.close();
  };
  const daSua = () => dangTai || o.value !== chu || anhCu.some((h, i) => anh[i] !== h);
  function huy(e) {
    e.preventDefault();
    if (!daSua() || confirm('Bỏ phần nội dung chưa áp dụng?')) khung.close();
  }
  const canhBao = (e) => {
    if (daSua()) {
      e.preventDefault();
      e.returnValue = '';
    }
  };
  khung.oncancel = huy;
  khung.querySelectorAll('[data-dong]').forEach((n) => (n.onclick = huy));
  window.addEventListener('beforeunload', canhBao);
  khung.onclose = () => {
    clearTimeout(hen);
    window.removeEventListener('beforeunload', canhBao);
    khung.remove();
  };
  document.body.append(khung);
  capNhat();
  khung.showModal();
}
