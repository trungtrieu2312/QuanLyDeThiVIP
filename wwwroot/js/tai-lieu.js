// Dùng URL tạm trong bộ nhớ để trình xem PDF không nhận mã đăng nhập trong địa chỉ.
export function ganTep(khung, tep, lienKet) {
  const cu = khung.dataset.tep;
  if (cu) URL.revokeObjectURL(cu);
  const diaChi = URL.createObjectURL(tep);
  khung.dataset.tep = diaChi;
  khung.src = diaChi;
  lienKet.href = diaChi;
  lienKet.hidden = khung.hidden = false;
}

export async function xemPdf(noiChua, de) {
  const hop = document.createElement('section');
  hop.className = 'xem-pdf';
  noiChua.append(hop);
  hop.innerHTML = `<div class="hang-pdf"><h3>Tài liệu đề thi</h3><select aria-label="Phiên bản tài liệu" class="form-control"></select></div>
 <div class="hang-pdf"><div class="nut-pdf"><button type="button" class="btn">Đề thi</button><button type="button" class="btn btn-secondary" hidden>Đáp án</button></div>
 <div class="nut-pdf"><a hidden target="_blank" rel="noopener">Mở riêng ↗</a><button type="button" class="btn-icon" title="Toàn màn hình"><i class="bi bi-arrows-fullscreen"></i></button></div></div>
 <p role="status" class="text-muted">Đang đọc tài liệu…</p><iframe hidden class="khung-pdf" title="Nội dung PDF"></iframe>`;
  const chon = hop.querySelector('select'),
    [nutDe, nutDapAn, phong] = hop.querySelectorAll('button'),
    khung = hop.querySelector('iframe'),
    mo = hop.querySelector('a'),
    bao = hop.querySelector('p');
  let luot = 0;
  const theoDoi = new MutationObserver(() => {
    if (!hop.isConnected || hop.closest('.modal-backdrop.hidden')) {
      luot++;
      if (khung.dataset.tep) URL.revokeObjectURL(khung.dataset.tep);
      khung.removeAttribute('src');
      theoDoi.disconnect();
    }
  });
  theoDoi.observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
  phong.onclick = () => (document.fullscreenElement ? document.exitFullscreen() : hop.requestFullscreen?.());
  const url = '/api/tai-lieu/' + de.id;
  try {
    const cacBan = await API.get(url);
    if (!cacBan.length) throw new Error('Không có bản PDF được phép xem.');
    chon.replaceChildren(
      ...cacBan.map(
        (b) =>
          new Option(
            'V' +
              b.soBan +
              ' · ' +
              GiaoDien.dinhDangNgayGio(b.lucTao) +
              (b.soBan === de.banDuyet ? ' · Đã duyệt' : b.lucGui ? ' · Đã gửi' : ' · Nháp'),
            b.soBan
          )
      )
    );
    async function xem(dapAn) {
      const lan = ++luot,
        ban = cacBan.find((b) => b.soBan === Number(chon.value));
      nutDapAn.hidden = !ban.coDapAn;
      nutDe.classList.toggle('btn-secondary', dapAn);
      nutDapAn.classList.toggle('btn-secondary', !dapAn);
      khung.hidden = mo.hidden = true;
      bao.textContent = 'Đang tải…';
      try {
        const { blob } = await taiTep(url + '/' + ban.soBan + '?dapAn=' + dapAn);
        if (lan !== luot || !hop.isConnected) return;
        bao.textContent =
          (ban.soBan !== de.banPdf ? 'Đang xem bản cũ · ' : '') +
          ban.tieuDe +
          ' · ' +
          (dapAn ? 'Đáp án' : 'Đề thi');
        ganTep(khung, blob, mo);
      } catch (loi) {
        if (luot === lan) bao.textContent = loi.message;
      }
    }
    chon.onchange = nutDe.onclick = () => xem(false);
    nutDapAn.onclick = () => xem(true);
    await xem(false);
  } catch (loi) {
    bao.textContent = loi.message;
  }
}
