import { $, esc, nut, bam, bang, tai } from '../../pages/cong-cu.js';

const url = '/api/tep-cau-hoi/';
const khoa = (q) => q.content.trim().toLowerCase();

export function moNhapTep(phan, lay, them, dong) {
  phan.innerHTML = `
    <div class="nhap-luoi">
      <div class="tha-tep">
        <input hidden id="tep-cau" type="file" accept=".docx,.xlsx" aria-label="Tệp câu hỏi">
        <i class="bi bi-cloud-arrow-up" aria-hidden="true"></i>
        <div aria-live="polite"><strong id="ten-tep">Kéo thả tệp câu hỏi vào đây</strong>
          <small id="co-tep">.docx hoặc .xlsx · Tối đa 8 MB và 1.000 câu</small>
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
    <div id="xem-tep"></div>`;
  const input = $('tep-cau'), vung = $('xem-tep'), tha = phan.querySelector('.tha-tep');
  const chon = $('chon-tep'), doc = $('doc-tep'), ten = $('ten-tep'), co = $('co-tep');
  let tep;
  function chonTep(files) {
    const file = files[0];
    if (!file) return;
    if (files.length !== 1 || !/\.(xlsx|docx)$/i.test(file.name) || !file.size || file.size > 8000000) {
      tep = null;
      vung.replaceChildren();
      ten.textContent = 'Kéo thả tệp câu hỏi vào đây';
      co.textContent = '.docx hoặc .xlsx · Tối đa 8 MB và 1.000 câu';
      tha.classList.remove('co-tep');
      tha.querySelector('i').className = 'bi bi-cloud-arrow-up';
      chon.textContent = 'Chọn tệp';
      doc.hidden = true;
      GiaoDien.baoLoi('Chọn một tệp .docx hoặc .xlsx có dữ liệu, tối đa 8 MB.');
      return;
    }
    tep = file;
    vung.replaceChildren();
    ten.textContent = file.name;
    co.textContent = Math.ceil(file.size / 1000).toLocaleString('vi-VN') + ' KB';
    chon.textContent = 'Đổi tệp';
    doc.hidden = false;
    tha.classList.add('co-tep');
    tha.querySelector('i').className = 'bi bi-file-earmark-check';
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
  bam('doc-tep', async () => {
    vung.replaceChildren();
    const file = tep;
    const form = new FormData();
    form.set('file', file);
    doc.textContent = 'Đang kiểm tra…';
    let rows;
    try {
      rows = await API.post(url + 'doc', form);
    } finally {
      doc.textContent = 'Kiểm tra tệp';
    }
    if (!vung.isConnected || tep !== file) return;
    const daCo = new Set(lay().questions.map(khoa));
    let hopLe = 0;
    const ds = rows.map(({ cau, loi }, i) => {
      const k = khoa(cau);
      const lyDo = loi || (daCo.has(k) ? 'Trùng nội dung' : '');
      if (!lyDo) { daCo.add(k); hopLe++; }
      return [
        '<input type="checkbox" aria-label="Chọn câu ' +
          (i + 1) +
          '" value="' +
          i +
          '" ' +
          (lyDo ? 'disabled' : 'checked') +
          '>',
        i + 1,
        esc(cau.content) +
          '<br>' +
          (cau.questionType === 'Essay' ? esc(cau.huongDanCham || 'Bổ sung hướng dẫn chấm trước khi gửi duyệt') :
          cau.options.map((a) => (a.isCorrect ? '✓ ' : '') + esc(a.content)).join(' · ')),
        esc(cau.score),
        lyDo ? '<span class="loi">' + esc(lyDo) + '</span>' : 'Hợp lệ',
      ];
    });
    vung.innerHTML =
      '<p role="status"><strong>' + hopLe + '/' + rows.length + ' câu hợp lệ</strong> · Câu đã chọn sẽ được thêm vào cuối đề.</p>' +
      '<label><span><input type="checkbox" id="chon-het"> Chọn tất cả câu hợp lệ</span></label>' +
      bang(['Chọn', 'STT', 'Câu hỏi và đáp án', 'Điểm', 'Kiểm tra'], ds) +
      nut('them-tu-tep', 'Thêm vào đề', true);
    const het = $('chon-het'),
      nutThem = $('them-tu-tep');
    const cacO = [...vung.querySelectorAll('tbody input:enabled')];
    const daChon = () => cacO.filter((o) => o.checked).map((o) => rows[+o.value].cau);
    function capNhat() {
      const chon = daChon();
      het.disabled = !cacO.length;
      het.checked = !!chon.length && chon.length === cacO.length;
      het.indeterminate = !!chon.length && !het.checked;
      nutThem.disabled = !chon.length;
      const tong = chon.reduce((n, q) => n + Math.round(100 * q.score), 0) / 100;
      nutThem.textContent =
        'Thêm ' + chon.length + '/' + rows.length + ' câu vào đề (' + tong.toLocaleString('vi-VN') + ' điểm)';
    }
    vung.onchange = (e) => {
      if (e.target === het) cacO.forEach((o) => (o.checked = het.checked));
      capNhat();
    };
    capNhat();
    bam('them-tu-tep', () => {
      const hienTai = new Set(lay().questions.map(khoa));
      const chon = daChon();
      if (!chon.length || chon.some((q) => hienTai.has(khoa(q))))
        throw Error('Nội dung đã thay đổi. Hãy kiểm tra lại tệp.');
      them(chon);
      dong();
    });
  });
}
