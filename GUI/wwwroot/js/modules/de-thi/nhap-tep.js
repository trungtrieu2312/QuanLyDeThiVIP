import { $, esc, nut, bam, bang, tai } from '../../pages/cong-cu.js';
import { dinhDang, quyDoiDiem } from './cau-hoi.js';
import { tinhDiemNhap } from './diem-nhap.js';

const url = '/api/tep-cau-hoi/';
const khoa = (cau) => cau.content.trim().normalize('NFC').toLowerCase();

export function moNhapTep(phan, lay, them, dong) {
  phan.innerHTML = `
    <div class="nhap-luoi">
      <div class="tha-tep">
        <input hidden id="tep-cau" type="file" multiple accept=".docx,.xlsx" aria-label="Tệp câu hỏi">
        <i class="bi bi-cloud-arrow-up" aria-hidden="true"></i>
        <div aria-live="polite"><strong id="ten-tep">Kéo thả một hoặc nhiều tệp</strong>
          <small id="co-tep">.docx và .xlsx · Tối đa 8 MB và 1.000 câu mỗi tệp</small>
        </div>
        <div class="nut-tep">
          <button type="button" id="chon-tep">Chọn tệp</button>
          <button type="button" id="doc-tep" hidden>Kiểm tra tệp</button>
        </div>
      </div>
      <div class="tai-mau">
        <strong>Tải tệp mẫu</strong>
        <button type="button" id="mau-word"><i class="bi bi-file-earmark-word-fill"></i>Mẫu Word <small>.docx</small><i class="bi bi-download"></i></button>
        <button type="button" id="mau-excel"><i class="bi bi-file-earmark-excel-fill"></i>Mẫu Excel <small>.xlsx</small><i class="bi bi-download"></i></button>
      </div>
    </div>
    <div id="ds-tep" aria-live="polite"></div>
    <div id="xem-tep"></div>`;
  const input = $('tep-cau'), vung = $('xem-tep'), tha = phan.querySelector('.tha-tep');
  const chon = $('chon-tep'), doc = $('doc-tep'), ten = $('ten-tep');
  const danhSach = $('ds-tep');
  const hangDoi = [];
  const boChon = new WeakSet();
  let canTheoTyLe = false, thangDiem = null;
  let cacO = [], cacCau = [];
  function hienTep() {
    vung.replaceChildren();
    vung.oninput = null;
    cacO = [];
    cacCau = [];
    vung.removeEventListener('doi-diem', capNhat);
    const coTep = hangDoi.length > 0;
    ten.textContent = coTep ? 'Đã chọn ' + hangDoi.length + ' tệp' : 'Kéo thả một hoặc nhiều tệp';
    chon.textContent = coTep ? 'Chọn thêm tệp' : 'Chọn tệp';
    doc.hidden = !coTep;
    tha.classList.toggle('co-tep', coTep);
    tha.querySelector('i').className = coTep ? 'bi bi-files' : 'bi bi-cloud-arrow-up';
    danhSach.innerHTML = hangDoi.map(({ tep }, i) =>
      '<div><strong>' + esc(tep.name) + '</strong><span>' +
      Math.ceil(tep.size / 1000).toLocaleString('vi-VN') + ' KB</span>' +
      '<button type="button" data-bo="' + i + '" aria-label="Bỏ ' + esc(tep.name) + '">Bỏ</button></div>'
    ).join('');
  }
  danhSach.onclick = (suKien) => {
    const nutBo = suKien.target.closest('[data-bo]');
    if (!nutBo || doc.disabled) return;
    hangDoi.splice(Number(nutBo.dataset.bo), 1);
    hienTep();
  };
  function chonTep(cacTep) {
    if (doc.disabled) return;
    const loi = [];
    const soCu = hangDoi.length;
    for (const tep of cacTep) {
      if (!/\.(xlsx|docx)$/i.test(tep.name) || !tep.size || tep.size > 8000000)
        loi.push(tep.name + ' cần là tệp .docx hoặc .xlsx có dữ liệu, tối đa 8 MB.');
      else if (hangDoi.some(muc => muc.tep.name === tep.name && muc.tep.size === tep.size &&
          muc.tep.lastModified === tep.lastModified))
        loi.push(tep.name + ' đã có trong danh sách.');
      else hangDoi.push({ tep });
    }
    if (soCu !== hangDoi.length) hienTep();
    if (loi.length) GiaoDien.baoLoi(loi.join(' '));
  }
  chon.onclick = () => input.click();
  input.onchange = () => { chonTep(input.files); input.value = ''; };
  tha.ondragover = (e) => { e.preventDefault(); tha.classList.add('dang-tha'); };
  tha.ondragleave = () => tha.classList.remove('dang-tha');
  tha.ondrop = (e) => {
    e.preventDefault();
    tha.classList.remove('dang-tha');
    chonTep(e.dataTransfer.files);
  };
  bam('mau-word', () => tai(url + 'mau?word=true', 'Mau-cau-hoi.docx'));
  bam('mau-excel', () => tai(url + 'mau', 'Mau-cau-hoi.xlsx'));
  // Mỗi tệp dùng một yêu cầu riêng. Một tệp hỏng không làm mất các tệp đã đọc.
  bam('doc-tep', async () => {
    hienTep();
    chon.disabled = true;
    danhSach.inert = true;
    try {
      for (const [i, muc] of hangDoi.entries()) {
        if (!vung.isConnected) return;
        doc.textContent = 'Đang kiểm tra ' + (i + 1) + '/' + hangDoi.length + '…';
        if (muc.cacDong) continue;
        const duLieu = new FormData();
        duLieu.set('file', muc.tep);
        try {
          muc.cacDong = await API.post(url + 'doc', duLieu);
          muc.loi = '';
        } catch (loi) {
          if (loi.status === 401 || loi.status === 403) throw loi;
          muc.loi = loi.message;
        }
      }
    } finally {
      chon.disabled = false;
      danhSach.inert = false;
      doc.textContent = 'Kiểm tra tệp';
    }
    if (!vung.isConnected) return;
    const daCo = new Set(lay().questions.map(khoa));
    const cacDong = [];
    for (const [i, muc] of hangDoi.entries()) {
      const trangThai = danhSach.children[i].querySelector('span');
      trangThai.textContent = muc.loi || muc.cacDong.length + ' câu';
      trangThai.classList.toggle('loi', !!muc.loi);
      if (muc.loi) continue;
      for (const [viTri, { cau, loi }] of muc.cacDong.entries()) {
        const noiDung = khoa(cau);
        const lyDo = loi || (daCo.has(noiDung) ? 'Trùng nội dung' : '');
        if (!lyDo) daCo.add(noiDung);
        cacDong.push({ cau, lyDo, tenTep: muc.tep.name, soCau: viTri + 1 });
      }
    }
    if (cacDong.length) hienBang(cacDong);
  });

  function daChon() {
    return cacO.filter(o => o.checked).map(o => cacCau[Number(o.value)]);
  }
  function tinh(cacCauMoi) {
    return tinhDiemNhap(lay().questions.concat(cacCauMoi), $('can-diem').checked ? $('thang-diem').value : null);
  }
  function capNhat() {
    const het = $('chon-het'), nutThem = $('them-tu-tep'), bao = $('tong-sau-nhap');
    const chon = daChon();
    het.disabled = !cacO.length;
    het.checked = !!chon.length && chon.length === cacO.length;
    het.indeterminate = !!chon.length && !het.checked;
    $('thang-diem').disabled = !$('can-diem').checked;
    nutThem.disabled = !chon.length;
    nutThem.textContent = 'Thêm ' + chon.length + ' câu vào đề';
    bao.classList.remove('loi');
    if (!chon.length) {
      bao.textContent = 'Chưa chọn câu nào.';
      return;
    }
    try {
      const { tong } = tinh(chon);
      const cu = lay().questions;
      const diemCu = cu.reduce((t, cau) => t + quyDoiDiem(cau.score), 0);
      const diemMoi = chon.reduce((t, cau) => t + quyDoiDiem(cau.score), 0);
      bao.textContent = dinhDang(diemCu) + ' điểm hiện có + ' + dinhDang(diemMoi) +
        ' điểm nhập thêm → ' + (cu.length + chon.length) + ' câu · ' + dinhDang(tong) + ' điểm';
    } catch (loi) {
      nutThem.disabled = true;
      bao.classList.add('loi');
      bao.textContent = loi.message;
    }
  }
  function hienBang(cacDong) {
    cacCau = cacDong.map(dong => dong.cau);
    const ds = cacDong.map(({ cau, lyDo, tenTep, soCau }, i) => [
      '<input type="checkbox" aria-label="Chọn câu ' + soCau + ' trong ' + esc(tenTep) +
        '" value="' + i + '" ' + (lyDo ? 'disabled' : boChon.has(cau) ? '' : 'checked') + '>',
      esc(tenTep) + '<br>Câu ' + soCau,
      esc(cau.content) + '<br>' +
        (cau.questionType === 'Essay' ? esc(cau.huongDanCham || 'Bổ sung hướng dẫn chấm trước khi gửi duyệt') :
          cau.options.map(a => (a.isCorrect ? '✓ ' : '') + esc(a.content)).join(' · ')),
      lyDo ? esc(cau.score) : dinhDang(quyDoiDiem(cau.score)),
      lyDo ? '<span class="loi">' + esc(lyDo) + '</span>' : 'Hợp lệ',
    ]);
    const hopLe = cacDong.filter(dong => !dong.lyDo).length;
    vung.innerHTML =
      '<label><span><input type="checkbox" id="chon-het"> Chọn tất cả ' + hopLe + '/' + ds.length + ' câu hợp lệ</span></label>' +
      bang(['Chọn', 'Tệp nguồn', 'Câu hỏi và đáp án', 'Điểm gốc', 'Kiểm tra'], ds) +
      '<div class="can-diem"><label><input type="checkbox" id="can-diem"> Cân theo thang điểm</label>' +
      '<input type="number" id="thang-diem" class="form-control" aria-label="Thang điểm" min="0.01" max="999" step="0.01">' +
      '<small>Điều chỉnh điểm tất cả các câu theo tỷ lệ. Hãy kiểm tra lại hướng dẫn chấm tự luận.</small></div>' +
      '<div class="ket-qua-nhap"><strong id="tong-sau-nhap" role="status"></strong>' +
      nut('them-tu-tep', 'Thêm vào đề', true) + '</div>';
    $('can-diem').checked = canTheoTyLe;
    $('thang-diem').value = thangDiem ?? ($('f-total').value || '10');
    cacO = [...vung.querySelectorAll('tbody input:enabled')];
    vung.oninput = (suKien) => {
      if (suKien.target === $('chon-het')) cacO.forEach(o => (o.checked = suKien.target.checked));
      // Giữ lựa chọn khi người dùng bổ sung hoặc bỏ một tệp rồi kiểm tra lại.
      for (const o of cacO) {
        const cau = cacCau[Number(o.value)];
        if (o.checked) boChon.delete(cau);
        else boChon.add(cau);
      }
      canTheoTyLe = $('can-diem').checked;
      thangDiem = $('thang-diem').value;
      capNhat();
    };
    vung.addEventListener('doi-diem', capNhat);
    capNhat();
    bam('them-tu-tep', () => {
      const hienTai = new Set(lay().questions.map(khoa));
      const chon = daChon();
      if (!chon.length || chon.some(cau => hienTai.has(khoa(cau))))
        throw Error('Nội dung đã thay đổi. Hãy kiểm tra lại tệp.');
      // Áp dụng cùng giới hạn nội dung với SoanDeBLL trước khi thay đổi đề.
      const maHoa = new TextEncoder();
      let soByte = 0;
      for (const cau of lay().questions.concat(chon)) {
        for (const chu of [cau.content, cau.huongDanCham, ...cau.options.map(dapAn => dapAn.content)]) {
          if (chu) soByte += maHoa.encode(chu.trim()).length;
          if (soByte > 3 * 1024 * 1024) throw Error('Nội dung cả đề vượt 3 MB. Hãy bớt câu hoặc giảm kích thước ảnh.');
        }
      }
      them(chon, tinh(chon));
      dong();
    });
  }
}
