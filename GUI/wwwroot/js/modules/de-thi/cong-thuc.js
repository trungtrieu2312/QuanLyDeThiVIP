// Các vị trí # được dùng chung cho chèn nhanh và các ô nhập trực quan.
const mau = [
  ['Phân số', 'a⁄b', '\\frac{#}{#}', ['Tử số', 'a'], ['Mẫu số', 'b']],
  ['Căn bậc hai', '√x', '\\sqrt{#}', ['Biểu thức', 'x']],
  [
    'Tích phân',
    '∫',
    '\\int_{#}^{#} #\\,d#',
    ['Cận dưới', '0'],
    ['Cận trên', '1'],
    ['Hàm số', 'x^2'],
    ['Biến', 'x'],
  ],
  ['Tổng', '∑', '\\sum_{#}^{#} #', ['Bắt đầu', 'i=1'], ['Kết thúc', 'n'], ['Số hạng', 'i']],
  ['Giới hạn', 'lim', '\\lim_{# \\to #} #', ['Biến', 'x'], ['Tiến tới', '0'], ['Hàm số', '\\frac{\\sin x}{x}']],
  [
    'Ma trận',
    '▦',
    '\\begin{pmatrix}# & # \\\\ # & #\\end{pmatrix}',
    ['Ô 1,1', 'a'],
    ['Ô 1,2', 'b'],
    ['Ô 2,1', 'c'],
    ['Ô 2,2', 'd'],
  ],
].map(([ten, kyHieu, khung, ...o]) => ({
  ten,
  kyHieu,
  o,
  dau: khung.indexOf('#'),
  tao(giaTri = o.map(([, x]) => x)) {
    let i = 0;
    return khung.replaceAll('#', () => giaTri[i++]);
  },
}));

function cacNut() {
  return mau
    .map(
      (m, i) =>
        `<button type="button" data-mau="${i}"><span aria-hidden="true">${m.kyHieu}</span>${m.ten}</button>`,
    )
    .join('');
}

// Nếu con trỏ nằm trong công thức thì sửa tại chỗ, tránh chèn hai cặp dấu lồng nhau.
function dangSua(o) {
  for (const m of NoiDung.cacDoan(o.value)) {
    if (m[1] === undefined) continue;
    const dau = m.index,
      cuoi = dau + m[0].length;
    if (
      (o.selectionStart >= dau + 2 && o.selectionEnd <= cuoi - 2) ||
      (o.selectionStart === dau && o.selectionEnd === cuoi)
    )
      return { dau, cuoi, chu: m[1] };
  }
}

export function ganCongThuc(khung, o, chen) {
  const nut = khung.querySelector('[data-mau-nhanh]');
  const bang = khung.querySelector('.bang-mau');
  bang.innerHTML = cacNut();
  function mo(bat) {
    bang.hidden = !bat;
    nut.setAttribute('aria-expanded', String(bat));
    if (bat) bang.querySelector('button').focus({ preventScroll: true });
  }
  nut.onclick = () => mo(bang.hidden);
  khung.addEventListener('pointerdown', (e) => {
    if (!bang.hidden && !bang.contains(e.target) && !nut.contains(e.target)) mo(false);
  });
  khung.addEventListener('focusin', (e) => {
    if (!bang.hidden && !bang.contains(e.target) && e.target !== nut) mo(false);
  });
  khung.addEventListener('keydown', (e) => {
    if (!bang.hidden && e.key === 'Escape') {
      e.preventDefault();
      mo(false);
      nut.focus();
    }
  });
  bang.onclick = (e) => {
    const b = e.target.closest('[data-mau]');
    if (!b) return;
    const m = mau[b.dataset.mau];
    const cu = dangSua(o);
    const benTrong = cu && o.selectionStart !== cu.dau;
    mo(false);
    const dau = benTrong ? '' : '\\(';
    chen(dau + m.tao() + (benTrong ? '' : '\\)'), dau.length + m.dau, m.o[0][1].length);
  };
  khung.querySelector('[data-toan]').onclick = () => {
    const cu = dangSua(o);
    const chon = o.value.slice(o.selectionStart, o.selectionEnd);
    moHop(cu?.chu ?? chon, cu !== undefined, (chu) => {
      if (cu) o.setSelectionRange(cu.dau, cu.cuoi);
      chen('\\(' + chu + '\\)');
    });
  };
  khung.querySelectorAll('[data-dau]').forEach((nut) => {
    nut.onclick = () => {
      const chon = o.value.slice(o.selectionStart, o.selectionEnd);
      const dau = nut.dataset.dau;
      const chiSo = dau === '^' || dau === '~';
      const cu = dangSua(o);
      const trong = cu && o.selectionStart !== cu.dau;
      const chu = chon || (chiSo ? '2' : 'Văn bản');
      if (trong) {
        const lenh = { '^': '^', '~': '_', '**': '\\mathbf', '*': '\\mathit', '++': '\\underline' }[dau];
        chen(lenh + '{' + chu + '}', lenh.length + 1, chu.length);
      } else chen(dau + chu + dau, dau.length, chu.length);
    };
  });
}

function moHop(banDau, sua, apDung) {
  const hop = document.createElement('dialog');
  hop.className = 'soan-nang-cao lap-toan';
  hop.setAttribute('aria-labelledby', 'ten-hop-toan');
  hop.innerHTML = `<header><h3 id="ten-hop-toan">${sua ? 'Sửa' : 'Tạo'} công thức</h3>
    <button class="btn-icon" aria-label="Đóng" data-huy><i class="bi bi-x-lg"></i></button></header>
    <div class="than-toan">
      <div class="cac-mau">${cacNut()}</div>
      <div class="bien-toan"></div>
      <label>Mã LaTeX<input class="ma-toan" maxlength="800" placeholder="Ví dụ: x^2 + y^2 = z^2" spellcheck="false" autocomplete="off"></label>
      <div class="ket-qua-toan" aria-label="Xem trước công thức"></div>
      <small role="status"></small>
    </div>
    <footer><button class="btn btn-secondary" data-huy>Hủy</button>
    <button class="btn" data-chen>${sua ? 'Cập nhật' : 'Chèn công thức'}</button></footer>`;
  const tim = (s) => hop.querySelector(s);
  const ma = tim('.ma-toan'),
    bien = tim('.bien-toan'),
    xem = tim('.ket-qua-toan'),
    luu = tim('[data-chen]');
  let hen;
  function ve() {
    const chu = ma.value.trim();
    const ketQua = chu && !/\\[()]|\[ảnh:/.test(chu) ? NoiDung.congThuc(chu) : '';
    luu.disabled =
      !ketQua ||
      ketQua.includes('loi-soan') ||
      Array.from(bien.children).some((n) => !n.querySelector('input').value.trim());
    tim('small').textContent = !chu
      ? 'Chọn mẫu hoặc nhập LaTeX, không cần dấu bao.'
      : luu.disabled
        ? 'Kiểm tra các ô và cú pháp LaTeX (tối đa 800 ký tự).'
        : 'Có thể sửa trực tiếp mã LaTeX trước khi chèn.';
    if (!luu.disabled || !chu) xem.innerHTML = ketQua;
    xem.classList.toggle('dang-sua', luu.disabled);
  }
  function henVe() {
    luu.disabled = true;
    clearTimeout(hen);
    hen = setTimeout(ve, 180);
  }
  function boMau() {
    bien.replaceChildren();
    hop.querySelectorAll('[data-mau]').forEach((b) => b.setAttribute('aria-pressed', 'false'));
  }
  function dungMau(nut) {
    boMau();
    nut.setAttribute('aria-pressed', 'true');
    const m = mau[nut.dataset.mau];
    const cacO = m.o.map(([ten, chu]) => {
      const nhan = document.createElement('label'),
        o = document.createElement('input');
      nhan.textContent = ten;
      o.value = chu;
      o.maxLength = 180;
      nhan.append(o);
      bien.append(nhan);
      return o;
    });
    bien.oninput = () => {
      ma.value = m.tao(cacO.map((o) => o.value));
      henVe();
    };
    ma.value = m.tao();
    clearTimeout(hen);
    ve();
    cacO[0].focus();
    cacO[0].select();
  }
  tim('.cac-mau').onclick = (e) => {
    const nut = e.target.closest('[data-mau]');
    if (nut) dungMau(nut);
  };
  ma.oninput = () => {
    boMau();
    henVe();
  };
  luu.onclick = () => {
    apDung(ma.value.trim());
    hop.close();
  };
  function huy(e) {
    e.preventDefault();
    if (ma.value === banDau || confirm('Bỏ công thức đang chỉnh sửa?')) hop.close();
  }
  const canhBao = (e) => {
    if (ma.value !== banDau) {
      e.preventDefault();
      e.returnValue = '';
    }
  };
  window.addEventListener('beforeunload', canhBao);
  hop.oncancel = huy;
  hop.querySelectorAll('[data-huy]').forEach((n) => (n.onclick = huy));
  hop.onclose = () => {
    clearTimeout(hen);
    window.removeEventListener('beforeunload', canhBao);
    hop.remove();
  };
  document.body.append(hop);
  hop.showModal();
  ma.value = banDau;
  boMau();
  ve();
  ma.focus();
  ma.select();
}
