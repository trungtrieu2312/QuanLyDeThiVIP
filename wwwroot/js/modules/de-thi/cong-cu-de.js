import { $, esc, nut, nhap, bam, bang, tai } from '../../pages/cong-cu.js';
import { moKho } from '../../pages/ngan-hang.js';

export function congCu(toi, lay, them, dongBo) {
  const css = document.createElement('link');
  css.rel = 'stylesheet';
  css.href = '/css/cong-cu.css';
  document.head.append(css);
  $('body').insertAdjacentHTML(
    'beforebegin',
    '<section class="cong-cu" id="tien-ich"><div class="hop"><div class="hang">' +
      nut('chon-kho', 'Ngân hàng và ma trận') +
      nut('moc', 'Lịch sử phiên bản') +
      nut('tron', 'Trộn mã đề') +
      nut('dong-tien-ich', 'Thu gọn') +
      '</div><div id="phan"></div></div></section>',
  );
  const phan = $('phan');
  bam('dong-tien-ich', () => phan.replaceChildren());
  bam('chon-kho', async () => {
    const mon = +$('f-subject').value;
    if (!mon) throw Error('Chọn môn học trong thông tin đề trước.');
    phan.innerHTML = '<div class="cong-cu" id="kho"></div>';
    await moKho(toi, mon, (cau) => {
      if (+$('f-subject').value !== mon) throw Error('Môn học đã thay đổi. Mở lại ngân hàng.');
      them(cau);
      phan.replaceChildren();
    });
  });
  function daLuu() {
    const s = lay();
    if (!s.id || s.thayDoi || s.ban) throw Error('Hãy lưu đề trước khi thực hiện.');
    return s;
  }
  bam('moc', async () => {
    const { id } = lay();
    if (!id) throw Error('Chưa có phiên bản. Hãy lưu đề.');
    const url = '/api/soan/' + id + '/moc';
    const ds = await API.get(url);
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
    for (const x of ds)
      bam('v' + x.so, async () => {
        const cu = await API.get(url + '?so=' + x.so);
        const nay = lay().questions;
        const chuoi = (s) => (s.startsWith('@DT1:') ? JSON.parse(s.slice(5)).chu : s);
        const hien = (q) =>
          q
            ? '<pre>' +
              esc(chuoi(q.content)) +
              '\n' +
              q.options.map((a) => (a.isCorrect ? '✓ ' : '') + esc(chuoi(a.content))).join('\n') +
              '</pre>' +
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
    const { id } = daLuu();
    const url = '/api/ma-de/' + id;
    phan.innerHTML =
      '<div class="hang">' +
      nhap('dau', 'Mã đầu', 101, 'number') +
      nhap('so-ma', 'Số mã', 4, 'number') +
      nhap('khoa-cau', 'Giữ nguyên câu (ví dụ 1,2,5)') +
      '</div><p><input type="checkbox" id="tc" checked> Trộn câu &nbsp; <input type="checkbox" id="td" checked> Trộn đáp án</p><p>Khóa tất cả câu dùng chung đoạn văn hoặc phụ thuộc thứ tự. Câu tự luận giữ vị trí. Lưu thay đổi nội dung sẽ cần trộn lại.</p>' +
      nut('sinh-ma', 'Tạo bộ mã', true) +
      '<div id="cac-ma"></div>';
    async function hien() {
      const ds = await API.get(url);
      $('cac-ma').innerHTML =
        '<div class="hang">' +
        ds.map((x) => nut('ma' + x.ma, 'Mã ' + x.ma)).join('') +
        '</div><div id="xem-ma"></div>';
      if (ds.length) {
        $('cac-ma').insertAdjacentHTML('afterbegin', nut('dap-an', 'Tải bảng đáp án Excel'));
        bam('dap-an', () => tai(url + '/dap-an', 'Dap-an.xlsx'));
      }
      for (const x of ds)
        bam('ma' + x.ma, async () => {
          const d = await API.get(url + '?ma=' + x.ma);
          $('xem-ma').innerHTML =
            '<h3>' +
            esc(d.title) +
            '</h3>' +
            bang(
              ['Câu', 'Nội dung', 'Đáp án'],
              d.questions.map((q) => [
                q.orderNo,
                esc(q.content),
                q.options
                  .map((a) => (a.isCorrect ? '✓ ' : '') + esc(a.label + '. ' + a.content))
                  .join('<br>'),
              ]),
            );
        });
    }
    bam('sinh-ma', async () => {
      if (
        !(await GiaoDien.xacNhan({
          title: 'Tạo bộ mã?',
          message: 'Thay bộ mã của phiên bản đang soạn. Hãy kiểm tra trước khi gửi.',
        }))
      )
        return;
      await API.post(url, {
        phienBan: daLuu().phienBan,
        dau: +$('dau').value,
        so: +$('so-ma').value,
        cau: $('tc').checked,
        dap: $('td').checked,
        khoa: $('khoa-cau')
          .value.split(',')
          .filter((s) => s.trim())
          .map(Number),
      });
      await hien();
    });
    await hien();
  });
}
