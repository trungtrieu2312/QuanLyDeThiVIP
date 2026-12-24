import { $, esc, nut, nhap, bam, bang, tai } from '../../pages/cong-cu.js';
import { moKho } from '../../pages/ngan-hang.js?v=13';
import { ganHuongDan } from '../../pages/huong-dan.js?v=13';
import { moNhapTep } from './nhap-tep.js?v=13';

export function congCu(toi, lay, them, dongBo, capNhat) {
  const css = document.createElement('link');
  css.rel = 'stylesheet';
  css.href = '/css/cong-cu.css?v=13';
  document.head.append(css);
  const muc = [
    ['nhap-tep', 'cloud-arrow-up', 'Nhập Word / Excel'],
    ['chon-kho', 'collection', 'Ngân hàng & ma trận'],
    ['nhom-cau', 'layers', 'Nhóm câu hỏi'],
    ['moc', 'clock-history', 'Lịch sử phiên bản'],
    ['tron', 'shuffle', 'Trộn mã đề'],
  ];
  $('body').insertAdjacentHTML('beforebegin',
    '<section class="cong-cu" id="tien-ich"><div class="hop"><div class="thanh-tien-ich">' +
    muc.map(([id, icon, ten]) => nut(id, '<i class="bi bi-' + icon + '"></i>' + ten)).join('') +
    nut('hd-de', '<i class="bi bi-question-circle"></i> Hướng dẫn sử dụng') +
    nut('dong-tien-ich', '<i class="bi bi-chevron-up"></i> Thu gọn') +
    '</div><div id="phan"></div></div></section>');
  ganHuongDan($('hd-de'), 'de');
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
    if ($('tep-cau') && !$('kho')) return;
    hienMuc('nhap-tep');
    moNhapTep(phan, lay, them, dong);
  };
  if (lay().questions.length) dong();
  else $('nhap-tep').click();
  bam('chon-kho', async () => {
    const mon = +$('f-subject').value;
    if (!mon) throw Error('Chọn môn học trong thông tin đề trước.');
    hienMuc('chon-kho');
    phan.innerHTML = '<div class="cong-cu" id="kho"></div>';
    await moKho(
      toi,
      mon,
      (cau, cheDo) => {
        if (+$('f-subject').value !== mon) throw Error('Môn học đã thay đổi. Mở lại ngân hàng.');
        them(cau, cheDo);
        dong();
      },
      lay,
    );
  });
  bam('nhom-cau', () => {
    hienMuc('nhom-cau');
    function ve() {
      const { questions: ds } = lay();
      const nhom = [...new Set(ds.map((q) => q.nhom).filter(Boolean))];
      phan.innerHTML =
        '<p>Nhập khoảng câu liền nhau. Khi trộn, nhóm di chuyển cùng nhau. Nếu có câu tự luận hoặc câu khóa, cả nhóm giữ vị trí.</p><div class="hang">' +
        nhap('tu', 'Từ câu', 1, 'number') +
        nhap('den', 'Đến câu', Math.min(2, ds.length), 'number') +
        '</div><label>Đoạn dẫn chung<textarea maxlength="8000" id="doan" class="form-control"></textarea></label><p><input type="checkbox" id="dao"> Cho phép đảo thứ tự các câu bên trong nhóm</p>' +
        nut('ghep', 'Gộp hoặc cập nhật nhóm', true) +
        (nhom.length
          ? bang(
              ['Nhóm', 'Câu', 'Đoạn dẫn', 'Thao tác'],
              nhom.map((n) => {
                const viTri = ds.flatMap((x, i) => (x.nhom === n ? [i + 1] : []));
                const x = ds[viTri[0] - 1];
                return [
                  esc(n),
                  viTri.join(', '),
                  esc(x.doanChung || '—'),
                  nut('sua-n' + n, 'Sửa') + nut('tach' + n, 'Tách'),
                ];
              }),
            )
          : '');
      for (const n of nhom) {
        bam('sua-n' + n, () => {
          const ids = ds.flatMap((x, i) => (x.nhom === n ? [i + 1] : []));
          $('tu').value = ids[0];
          $('den').value = ids.at(-1);
          $('doan').value = ds[ids[0] - 1].doanChung || '';
          $('dao').checked = !!ds[ids[0] - 1].tronNhom;
        });
        bam('tach' + n, () => {
          if (lay().ban) return;
          ds.filter((q) => q.nhom === n).forEach((q) =>
            Object.assign(q, { nhom: 0, doanChung: null, tronNhom: false }),
          );
          capNhat();
          ve();
        });
      }
      bam('ghep', () => {
        const tu = +$('tu').value,
          den = +$('den').value;
        if (
          lay().ban ||
          !Number.isInteger(tu) ||
          !Number.isInteger(den) ||
          tu < 1 ||
          den > ds.length ||
          tu >= den
        )
          throw Error('Chọn từ hai câu liền nhau trong đề.');
        const chon = ds.slice(tu - 1, den);
        const daCo = new Set(chon.map((x) => x.nhom).filter(Boolean));
        if (ds.some((q) => daCo.has(q.nhom) && !chon.includes(q)) || daCo.size > 1)
          throw Error('Tách nhóm cũ trước khi thay đổi phạm vi.');
        const n = daCo.values().next().value || Math.max(0, ...nhom) + 1;
        for (const q of chon)
          Object.assign(q, {
            nhom: n,
            doanChung: $('doan').value.trim() || null,
            tronNhom: $('dao').checked,
          });
        capNhat();
        ve();
      });
    }
    ve();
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
    for (const x of ds)
      bam('v' + x.so, async () => {
        const cu = await API.get(url + '?so=' + x.so);
        if (luot !== lan + 1) return;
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
    hienMuc('tron');
    const lan = luot;
    const url = '/api/ma-de/' + id;
    phan.innerHTML =
      '<div class="hang">' +
      nhap('dau', 'Mã đầu', 101, 'number') +
      nhap('so-ma', 'Số mã', 4, 'number') +
      nhap('khoa-cau', 'Giữ nguyên câu (ví dụ 1,2,5)') +
      '</div><p><input type="checkbox" id="tc" checked> Trộn câu &nbsp; <input type="checkbox" id="td" checked> Trộn đáp án</p><p>Dùng Nhóm câu hỏi cho các câu chung đoạn dẫn. Câu tự luận giữ vị trí. Lưu thay đổi nội dung sẽ cần trộn lại.</p>' +
      nut('sinh-ma', 'Tạo bộ mã', true) +
      '<div id="cac-ma"></div>';
    async function hien() {
      const ds = await API.get(url);
      if (lan !== luot) return;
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
          if (lan !== luot) return;
          $('xem-ma').innerHTML =
            '<h3>' +
            esc(d.title) +
            '</h3>' +
            bang(
              ['Câu', 'Nội dung', 'Đáp án'],
              d.questions.map((q) => [
                q.orderNo,
                (q.doanChung && d.questions[q.orderNo - 2]?.nhom !== q.nhom
                  ? '<p>' + esc(q.doanChung) + '</p>'
                  : '') + esc(q.content),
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
