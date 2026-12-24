import { moTronMa } from './tron-ma-de.js';
import { $, esc, nut, bam, bang } from '../../pages/cong-cu.js';
import { ganHuongDan } from '../../pages/huong-dan.js?v=15';
import { moNhapTep } from './nhap-tep.js?v=14';

export function congCu(lay, them, dongBo) {
  const css = document.createElement('link');
  css.rel = 'stylesheet';
  css.href = '/css/cong-cu.css?v=14';
  document.head.append(css);
  const muc = [
    ['nhap-tep', 'cloud-arrow-up', 'Nhập Word / Excel'],
    ['moc', 'clock-history', 'Lịch sử phiên bản'],
    ['tron', 'shuffle', 'Trộn mã đề'],
  ];
  $('body').insertAdjacentHTML('beforebegin',
    '<section class="cong-cu" id="tien-ich"><div class="hop"><div class="thanh-tien-ich">' +
    muc.map(([id, icon, ten]) => nut(id, '<i class="bi bi-' + icon + '"></i>' + ten)).join('') +
    nut('hd-de', '<i class="bi bi-question-circle"></i> Hướng dẫn sử dụng') +
    nut('dong-tien-ich', '<i class="bi bi-chevron-up"></i> Thu gọn') +
    '</div><div id="phan"></div></div></section>');
  ganHuongDan($('hd-de'));
  const phan = $('phan');
  let luot = 0;
  function hienMuc(id) {
    luot++;
    for (const [key] of muc) {
      $(key).setAttribute('aria-controls', 'phan');
      $(key).setAttribute('aria-expanded', String(key === id));
    }
    $('dong-tien-ich').hidden = !id;
    phan.replaceChildren();
  }
  const dong = () => hienMuc(null);
  $('dong-tien-ich').onclick = dong;
  $('nhap-tep').onclick = () => {
    if ($('tep-cau')) return;
    hienMuc('nhap-tep');
    moNhapTep(phan, lay, them, dong);
  };
  if (lay().questions.length) dong();
  else $('nhap-tep').click();
  function daLuu() {
    const s = lay();
    if (!s.id || s.thayDoi || s.ban) throw Error('Hãy lưu đề trước khi thực hiện.');
    return s;
  }
  bam('moc', async () => {
    const { id } = lay();
    if (!id) throw Error('Chưa có phiên bản. Hãy lưu đề.');
    const url = '/api/soan/' + id + '/moc';
    const lan = ++luot;
    const ds = await API.get(url);
    if (lan !== luot) return;
    hienMuc('moc');
    phan.innerHTML = ds.length
      ? bang(
          ['Phiên bản', 'Thời gian', 'Nguồn', ''],
          ds.map((x) => [
            'V' + x.so,
            GiaoDien.dinhDangNgayGio(x.luc_tao),
            x.tu_ban ? 'Từ V' + x.tu_ban : 'Lưu',
            nut('v' + x.so, 'Xem và so sánh'),
          ]),
        ) + '<div id="so-sanh"></div>'
      : 'Chưa có mốc. Bấm Lưu để tạo phiên bản đầu tiên.';
    let lanXem = 0;
    for (const x of ds)
      bam('v' + x.so, async () => {
        const xem = ++lanXem;
        const cu = await API.get(url + '?so=' + x.so);
        if (luot !== lan + 1 || xem !== lanXem) return;
        const nay = lay().questions;
        const chuoi = (s) => NoiDung.doc(s).chu;
        const hien = (q) =>
          q
            ? '<pre>' +
              esc(chuoi(q.content)) +
              '\n' +
              q.options.map((a) => (a.isCorrect ? '✓ ' : '') + esc(chuoi(a.content))).join('\n') +
              '</pre>' +
              (q.huongDanCham ? '<pre>Hướng dẫn chấm\n' + esc(q.huongDanCham) + '</pre>' : '') +
              esc(q.score) +
              ' điểm'
            : '—';
        $('so-sanh').innerHTML =
          '<h3>' +
          esc(cu.title) +
          ' · ' +
          cu.durationMinutes +
          ' phút · ' +
          cu.totalScore +
          ' điểm</h3>' +
          bang(
            ['Câu', 'V' + x.so, 'Hiện tại'],
            Array.from({ length: Math.max(nay.length, cu.questions.length) }, (_, i) => [
              i + 1,
              hien(cu.questions[i]),
              hien(nay[i]),
            ]),
          ) +
          nut('khoi-phuc', 'Khôi phục V' + x.so, true);
        bam('khoi-phuc', async () => {
          const s = daLuu();
          if (
            !(await GiaoDien.xacNhan({
              title: 'Khôi phục V' + x.so + '?',
              message: 'Tạo một phiên bản mới, giữ lại toàn bộ các mốc cũ.',
              focusCancel: true,
            }))
          )
            return;
          daLuu();
          $('body').inert = true;
          try {
            await API.post('/api/exams/' + id + '/restore/' + x.so + '?phienBan=' + s.phienBan);
            await dongBo.daLuu(id);
            location.reload();
          } finally {
            $('body').inert = false;
          }
        });
      });
  });
  bam('tron', async () => {
    if ($('cac-ma')) return;
    hienMuc('tron');
    await moTronMa(phan, lay, daLuu);
  });
}
