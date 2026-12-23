import { $, esc, nut, chon, nhap, bam, tai, bang } from './cong-cu.js';
const loai = [
  ['MultipleChoice', 'Trắc nghiệm'],
  ['Essay', 'Tự luận'],
];
const muc = [
  [1, 'Nhận biết'],
  [2, 'Thông hiểu'],
  [3, 'Vận dụng'],
  [4, 'Vận dụng cao'],
];
const kho = [
  ['Easy', 'Dễ'],
  ['Medium', 'Trung bình'],
  ['Hard', 'Khó'],
];
const ten = (ds, id) => ds.find((x) => x[0] === id)?.[1] || '';
const dsChu = 'ABCDEF'.split('');
const rut = (s) => (s.startsWith('@DT1:') ? JSON.parse(s.slice(5)).chu : s);
const trangThai = { Private: 'Cá nhân', Pending: 'Chờ duyệt', Shared: 'Dùng chung' };
if ($('cong-cu')) {
  const toi = BoCuc.khoiTao({ title: 'Ngân hàng câu hỏi', roles: ['GiaoVien', 'TruongBoMon'] });
  if (toi) batDau(toi).catch((e) => ($('cong-cu').textContent = e.message));
}
async function batDau(toi) {
  const { mon } = await API.get('/api/bao-cao/loc');
  if (!mon.length) throw Error('Chưa có môn học trong bộ môn.');
  $('cong-cu').innerHTML =
    '<div class="hop">' +
    chon(
      'mon-kho',
      'Môn học',
      mon.map((x) => [x.id, x.name]),
    ) +
    '</div><div id="kho" class="cong-cu"></div>';
  $('mon-kho').onchange = () => moKho(toi, +$('mon-kho').value).catch((e) => GiaoDien.baoLoi(e.message));
  await $('mon-kho').onchange();
}
export async function moKho(toi, mon, them) {
  const url = '/api/kho/' + mon,
    root = $('kho');
  root.textContent = 'Đang tải…';
  const data = await API.get(url);
  if (!root.isConnected || (!them && +$('mon-kho').value !== mon)) return;
  const chuong = data.chuong.map((c) => [c.id, c.ten]);
  const ds = data.cau.map((x) => ({ ...x, cau: JSON.parse(x.du_lieu) }));
  const tatCa = [[0, 'Tất cả']];
  const taiLai = () => moKho(toi, mon, them);
  root.innerHTML =
    '<section class="hop"><div class="hang">' +
    nhap('ten-chuong', 'Chương mới') +
    nut('them-chuong', 'Thêm chương') +
    '</div></section>';
  bam('them-chuong', async () => {
    if (!$('ten-chuong').value.trim()) throw Error('Nhập tên chương');
    await API.post(url + '/chuong', $('ten-chuong').value);
    await taiLai();
  });
  if (!chuong.length) {
    root.insertAdjacentHTML('beforeend', '<p>Thêm chương đầu tiên để nhập câu hỏi.</p>');
    return;
  }
  root.insertAdjacentHTML(
    'beforeend',
    '<section class="hop"><div class="hang">' +
      chon('chuong', 'Chương mặc định', chuong) +
      nut('them-cau', '+ Thêm câu hỏi', true) +
      nut('word', 'Mẫu Word') +
      nut('excel', 'Mẫu Excel') +
      '</div>' +
      '<div id="sua"></div><details><summary>Nhập Word hoặc Excel</summary><p>Dùng mẫu .xlsx hoặc .docx văn bản. Mỗi dòng Word là một đoạn. Đánh dấu * trước lựa chọn đúng hoặc ghi Đáp án: B. Tối đa 1.000 câu, 8 MB.</p><div class="hang"><input id="tep" type="file" accept=".docx,.xlsx">' +
      nut('doc', 'Kiểm tra tệp') +
      '</div><div id="truoc"></div></details></section>' +
      '<section class="hop"><details><summary>Ma trận và tạo đề tự động</summary><div class="hang">' +
      chon('mau', 'Ma trận', [[0, 'Tạo mới'], ...data.mau.map((m) => [m.id, m.ten])]) +
      nhap('ten-mau', 'Tên mẫu') +
      '</div><div id="o"></div><div class="hang">' +
      nut('them-o', '+ Thêm dòng') +
      nut('tao', 'Tạo từ ma trận', true) +
      nut('luu-mau', 'Lưu mẫu và tạo') +
      '</div><p id="tong"></p></details></section>' +
      '<section class="hop"><div class="hang">' +
      nhap('tim', 'Tìm nội dung') +
      chon('loc-c', 'Chương', tatCa.concat(chuong)) +
      chon('loc-k', 'Độ khó', tatCa.concat(kho)) +
      chon('loc-m', 'Mức', tatCa.concat(muc)) +
      chon('loc-l', 'Loại', tatCa.concat(loai)) +
      '</div><div id="ds"></div><div class="hang">' +
      (toi.role === 'GiaoVien'
        ? nut('chon-cau', them ? 'Thêm vào đề' : 'Soạn đề từ câu đã chọn', true)
        : '') +
      '</div><div id="sinh"></div></section>',
  );
  const daChon = new Set();
  function ve() {
    const rows = ds.filter(
      (x) =>
        (!+$('loc-c').value || x.chuong === +$('loc-c').value) &&
        (!+$('loc-m').value || x.muc === +$('loc-m').value) &&
        ($('loc-k').value === '0' || x.cau.difficulty === $('loc-k').value) &&
        ($('loc-l').value === '0' || x.loai === $('loc-l').value) &&
        rut(x.cau.content).toLowerCase().includes($('tim').value.toLowerCase()),
    );
    $('ds').innerHTML =
      '<p>' +
      rows.length +
      ' / ' +
      ds.length +
      ' câu · Đã chọn ' +
      daChon.size +
      '</p>' +
      bang(
        ['Chọn', 'Nội dung', 'Chương', 'Phân loại', 'Đã dùng', 'Thao tác'],
        rows.map((x) => {
          const q = x.cau,
            id = x.id,
            mine = x.nguoi === toi.id;
          return [
            '<input aria-label="Câu ' +
              id +
              '" type="checkbox" data-id="' +
              id +
              '" ' +
              (daChon.has(id) ? 'checked' : '') +
              '>',
            '<details><summary>#' +
              id +
              ' · ' +
              esc(rut(q.content).slice(0, 110)) +
              '</summary><pre>' +
              esc(rut(q.content)) +
              '</pre>' +
              q.options
                .map((a) => '<p>' + (a.isCorrect ? '✓ ' : '') + esc(rut(a.content)) + '</p>')
                .join('') +
              '</details>',
            esc(x.ten),
            ten(kho, q.difficulty) + ' · ' + ten(muc, x.muc) + '<br>' + trangThai[x.trang_thai],
            x.da_dung,
            (mine
              ? nut('s' + id, 'Sửa') +
                nut('a' + id, 'Lưu trữ') +
                (x.trang_thai === 'Private' ? nut('p' + id, 'Chia sẻ') : '')
              : '') +
              (toi.role === 'TruongBoMon' && x.trang_thai === 'Pending'
                ? nut('d' + id, 'Duyệt') + nut('t' + id, 'Trả lại')
                : ''),
          ];
        }),
      );
    for (const x of rows) {
      if ($('s' + x.id)) bam('s' + x.id, () => sua(x));
      for (const [key, den] of Object.entries({ a: 'Archived', p: 'Pending', d: 'Shared', t: 'Private' })) {
        const id = key + x.id;
        if ($(id))
          bam(id, async () => {
            if (
              !(await GiaoDien.xacNhan({
                title: $(id).textContent + ' câu #' + x.id + '?',
                message: rut(x.cau.content).slice(0, 200),
              }))
            )
              return;
            await API.put(url + '/cau/' + x.id + '?den=' + den + '&lan=' + x.lan);
            await taiLai();
          });
      }
    }
  }
  $('ds').onchange = (e) => {
    const id = +e.target.dataset.id;
    if (id) {
      if (e.target.checked) daChon.add(id);
      else daChon.delete(id);
      ve();
    }
  };
  for (const id of ['tim', 'loc-c', 'loc-k', 'loc-m', 'loc-l']) $(id).oninput = ve;
  ve();
  function sua(x = {}, capNhat) {
    const q = x.cau || { options: [] };
    $('sua').innerHTML =
      '<label>Nội dung<textarea class="form-control" id="nd"></textarea></label><div class="hang">' +
      chon('c-ch', 'Chương', chuong) +
      chon('loai', 'Loại', loai) +
      chon('muc', 'Mức', muc) +
      chon('kho-c', 'Độ khó', kho) +
      nhap('diem', 'Điểm', q.score ?? 1, 'number') +
      '</div><div id="da"><div class="hang">' +
      dsChu.map((a, i) => nhap('a' + i, a, q.options[i]?.content)).join('') +
      chon(
        'dung',
        'Đáp án đúng',
        dsChu.map((a, i) => [i, a]),
      ) +
      '<p><input type="checkbox" id="giu"> Giữ nguyên thứ tự đáp án</p></div></div><div class="hang">' +
      nut('ghi', capNhat ? 'Cập nhật xem trước' : 'Lưu cá nhân', true) +
      nut('bo', 'Hủy') +
      '</div>';
    $('nd').value = q.content || '';
    $('c-ch').value = x.chuong || $('chuong').value;
    $('muc').value = x.muc || 1;
    $('loai').value = q.questionType || 'MultipleChoice';
    $('kho-c').value = q.difficulty || 'Medium';
    $('giu').checked = !!q.khoaTron;
    $('dung').value = Math.max(
      0,
      q.options.findIndex((a) => a.isCorrect),
    );
    $('loai').onchange = () => ($('da').hidden = $('loai').value === 'Essay');
    $('loai').onchange();
    $('nd').focus();
    bam('bo', () => $('sua').replaceChildren());
    bam('ghi', async () => {
      const options = dsChu
        .map((_, i) => ({ content: $('a' + i).value.trim(), isCorrect: i === +$('dung').value }))
        .filter((a) => a.content);
      const dong = {
        id: x.id || 0,
        lan: x.lan || 0,
        chuong: +$('c-ch').value,
        muc: +$('muc').value,
        cau: {
          content: $('nd').value.trim(),
          questionType: $('loai').value,
          difficulty: $('kho-c').value,
          score: +$('diem').value,
          khoaTron: $('giu').checked,
          options: $('da').hidden ? [] : options,
        },
      };
      if (capNhat) {
        const c = dong.cau;
        if (
          !c.content ||
          !dong.muc ||
          !dong.chuong ||
          !c.questionType ||
          !c.difficulty ||
          c.score < 0 ||
          c.score > 100 ||
          (c.questionType === 'MultipleChoice' &&
            (c.options.length < 2 || c.options.filter((a) => a.isCorrect).length !== 1))
        )
          throw Error('Kiểm tra nội dung, chương, mức, điểm và đáp án đúng.');
        $('sua').replaceChildren();
        capNhat(dong);
        return;
      }
      await API.post(url + '/cau', [dong]);
      await taiLai();
    });
  }
  bam('them-cau', () => sua());
  function duaVao(cau) {
    if (!cau.length) throw Error('Chọn ít nhất một câu');
    if (them) return them(cau);
    sessionStorage.setItem('exam-draft:' + toi.id + ':pick', JSON.stringify({ mon, cau }));
    location.assign('/giaovien/exam-edit.html?chon=1');
  }
  if ($('chon-cau'))
    bam('chon-cau', () => duaVao(ds.filter((x) => daChon.has(x.id)).map((x) => ({ ...x.cau, nguon: x.id }))));
  bam('word', () => tai(url + '/mau?word=true', 'Cau-hoi.docx'));
  bam('excel', () => tai(url + '/mau', 'Cau-hoi.xlsx'));
  bam('doc', async () => {
    const file = $('tep').files[0];
    if (!file || file.size > 8000000) throw Error('Chọn tệp tối đa 8 MB');
    const f = new FormData();
    f.set('file', file);
    $('truoc').replaceChildren();
    $('tep').onchange = () => $('truoc').replaceChildren();
    const rows = await API.post('/api/kho/doc', f);
    function xemNhap() {
      const names = new Set(ds.map((x) => x.cau.content.trim().toLowerCase()));
      const valid = [];
      $('truoc').innerHTML =
        bang(
          ['STT', 'Câu và đáp án', 'Kiểm tra', ''],
          rows.map((x, i) => {
            const id = x.chuong
              ? chuong.find((c) => c[1].toLowerCase() === x.chuong.toLowerCase())?.[0]
              : +$('chuong').value;
            const key = x.cau.content.trim().toLowerCase();
            const loi = x.loi || (!id ? 'Không tìm thấy chương' : names.has(key) ? 'Trùng câu' : '');
            if (!loi) {
              names.add(key);
              valid.push({ ...x, chuong: id });
            }
            return [
              i + 1,
              esc(x.cau.content) +
                '<br>' +
                x.cau.options.map((a) => (a.isCorrect ? '✓ ' : '') + esc(a.content)).join(' · '),
              loi ? '<span class="loi">' + esc(loi) + '</span>' : esc(ten(chuong, id)),
              nut('sua-dong' + i, 'Sửa'),
            ];
          }),
        ) + nut('nhap-file', 'Lưu ' + valid.length + '/' + rows.length + ' câu hợp lệ', true);
      if (toi.role === 'GiaoVien' && valid.length) {
        $('truoc').insertAdjacentHTML('beforeend', nut('nhap-thang', 'Đưa vào đề, không lưu kho'));
        bam('nhap-thang', () => duaVao(valid.map((x) => x.cau)));
      }
      rows.forEach((x, i) =>
        bam('sua-dong' + i, () =>
          sua(
            { ...x, chuong: chuong.find((c) => c[1].toLowerCase() === x.chuong.toLowerCase())?.[0] },
            (d) => {
              rows[i] = { ...d, chuong: ten(chuong, d.chuong) };
              xemNhap();
              $('truoc').scrollIntoView();
            },
          ),
        ),
      );
      $('nhap-file').disabled = !valid.length;
      bam('nhap-file', async () => {
        await API.post(url + '/cau', valid);
        await taiLai();
        GiaoDien.thanhCong('Đã nhập ' + valid.length + ' câu');
      });
    }
    xemNhap();
  });

  let stt = 0;
  function dong() {
    return [...$('o').children].map((row) => {
      const [chuong, muc, loai, so, diem] = [...row.querySelectorAll('select,input')].map((x) => x.value);
      return { chuong: +chuong, muc: +muc, loai, so: +so, diem: +diem };
    });
  }
  function tong() {
    const ds = dong();
    $('tong').textContent =
      ds.reduce((a, x) => a + x.so, 0) +
      ' câu · ' +
      ds.reduce((a, x) => a + x.so * x.diem, 0).toFixed(2) +
      ' điểm';
  }
  function themDong(o) {
    const k = 'mt' + ++stt;
    const row = document.createElement('div');
    row.className = 'hang';
    row.innerHTML =
      chon(k + 'c', 'Chương', chuong) +
      chon(k + 'm', 'Mức', muc) +
      chon(k + 'l', 'Loại', loai) +
      nhap(k + 's', 'Số câu', o?.so ?? 1, 'number') +
      nhap(k + 'd', 'Điểm/câu', o?.diem ?? 1, 'number') +
      nut(k + 'x', 'Xóa');
    $('o').append(row);
    if (o) {
      $(k + 'c').value = o.chuong;
      $(k + 'm').value = o.muc;
      $(k + 'l').value = o.loai;
    }
    bam(k + 'x', () => {
      row.remove();
      tong();
    });
    tong();
  }
  $('o').oninput = tong;
  $('mau').onchange = () => {
    const m = data.mau.find((x) => x.id === +$('mau').value);
    $('o').replaceChildren();
    $('ten-mau').value = m?.ten || '';
    if (m) JSON.parse(m.chi_tiet).forEach(themDong);
    else themDong();
  };
  themDong();
  bam('them-o', () => themDong());
  async function sinh(luu) {
    const cau = await API.post(url + '/ma-tran', { ten: $('ten-mau').value, dong: dong(), luu });
    $('sinh').innerHTML =
      '<h3>Đề sinh từ ma trận</h3>' +
      bang(
        ['Câu', 'Nội dung', 'Điểm'],
        cau.map((x, i) => [i + 1, esc(rut(x.content)), x.score]),
      ) +
      (toi.role === 'GiaoVien' ? nut('dua', 'Đưa vào đề', true) : '');
    if ($('dua')) bam('dua', () => duaVao(cau));
    $('sinh').scrollIntoView();
    if (luu) GiaoDien.thanhCong('Đã lưu mẫu ma trận');
  }
  bam('tao', () => sinh(false));
  bam('luu-mau', () => sinh(true));
}
