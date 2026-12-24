import { moNhapTep } from '../modules/de-thi/nhap-tep.js?v=13';
import { ganHuongDan } from './huong-dan.js?v=13';
import { $, esc, nut, chon, nhap, bam, bang } from './cong-cu.js';
const loai = [
  ['MultipleChoice', 'Trắc nghiệm'],
  ['Essay', 'Tự luận'],
];
const kho = [
  ['Easy', 'Dễ'],
  ['Medium', 'Trung bình'],
  ['Hard', 'Khó'],
];
const ten = (ds, id) => ds.find((x) => x[0] === id)?.[1] || '';
const dsChu = 'ABCD'.split('');
const rut = (s) => (s.startsWith('@DT1:') ? JSON.parse(s.slice(5)).chu : s);
const trangThai = { Private: 'Cá nhân', Pending: 'Chờ duyệt', Shared: 'Dùng chung' };
if ($('cong-cu')) {
  const toi = BoCuc.khoiTao({ title: 'Ngân hàng câu hỏi', roles: ['GiaoVien', 'TruongBoMon'] });
  if (toi)
    batDau(toi).catch((e) => {
      $('cong-cu').textContent =
        e.status === 403 && toi.role === 'TruongBoMon'
          ? 'Chưa có quyền phụ trách bộ môn. Nhờ Admin kiểm tra mục Bộ môn → Gán Trưởng bộ môn.'
          : e.message;
    });
}
async function batDau(toi) {
  if (toi.role === 'TruongBoMon') {
    document.title = 'Quản lý ngân hàng câu hỏi';
    document.querySelector('h1').textContent = document.title;
  }
  ganHuongDan($('hd-kho'), toi.role === 'GiaoVien' ? 'kho' : 'duyet');
  const mon = await API.get('/api/kho/mon-hoc');
  if (!mon.length) throw Error('Chưa có môn học trong bộ môn.');
  $('cong-cu').innerHTML =
    '<div class="hop mon-kho" id="chon-mon">' +
    chon(
      'mon-kho',
      'Môn học',
      mon.map((x) => [x.id, x.name]),
    ) +
    '<span>Chọn môn để xem câu hỏi và ma trận tương ứng.</span></div><div id="kho" class="cong-cu"></div>';
  $('mon-kho').onchange = () => moKho(toi, +$('mon-kho').value).catch((e) => GiaoDien.baoLoi(e.message));
  await $('mon-kho').onchange();
}
export async function moKho(toi, mon, them, lay = () => ({ questions: [] })) {
  const url = '/api/kho/' + mon,
    root = $('kho');
  const phien = Symbol();
  root.phienKho = phien;
  const dangMo = () => root.isConnected && root.phienKho === phien && (them || +$('mon-kho').value === mon);
  if (!them) {
    $('chon-mon').prepend($('mon-kho').closest('label'));
    $('chon-mon').hidden = false;
  }
  root.textContent = 'Đang tải…';
  const data = await API.get(url);
  if (!dangMo()) return;
  const chuong = data.chuong.map((c) => [c.id, c.ten]);
  let trang = data;
  const tatCa = [[0, 'Tất cả']];
  const taiLai = () => dangMo() && moKho(toi, mon, them, lay);
  const gv = toi.role === 'GiaoVien';
  root.replaceChildren();
  if (!gv) {
    root.innerHTML =
      '<section class="hop"><strong>Quản lý chương</strong><div class="hang">' +
      nhap('ten-chuong', 'Chương mới') +
      nut('them-chuong', 'Thêm chương', true) +
      '</div>' +
      (chuong.length
        ? '<details><summary>Đổi tên chương</summary><div class="hang">' +
          chon('chon-chuong', 'Chương', chuong) +
          nhap('ten-moi', 'Tên mới') +
          nut('doi-ten', 'Lưu tên chương') +
          '</div></details>'
        : '') +
      '</section>';
    bam('them-chuong', async () => {
      const ten = $('ten-chuong').value.trim();
      if (!ten) throw Error('Nhập tên chương');
      await API.post(url + '/chuong', ten);
      await taiLai();
      GiaoDien.thanhCong('Đã thêm chương');
    });
    if (chuong.length) {
      $('chon-chuong').onchange = () => ($('ten-moi').value = $('chon-chuong').selectedOptions[0].text);
      $('chon-chuong').onchange();
      bam('doi-ten', async () => {
        const ten = $('ten-moi').value.trim();
        if (!ten) throw Error('Nhập tên chương');
        await API.put(url + '/chuong/' + $('chon-chuong').value, ten);
        await taiLai();
        GiaoDien.thanhCong('Đã đổi tên chương');
      });
    }
  }
  if (!chuong.length) {
    root.insertAdjacentHTML(
      'beforeend',
      gv
        ? '<section class="hop">Môn này chưa có chương. Hãy liên hệ trưởng bộ môn để thêm chương trước khi nhập câu hỏi.</section>'
        : '<p>Thêm chương đầu tiên để giáo viên có thể nhập câu hỏi.</p>',
    );
    return;
  }
  const mauTheoId = new Map(data.mau.map((m) => [m.id, { ...m, noiDung: JSON.parse(m.chi_tiet) }]));
  const dsMau = [...mauTheoId.values()].map((m) => [
    m.id,
    (m.noiDung.chuan ? 'Chuẩn · ' : 'Cá nhân · ') + m.ten,
  ]);
  root.insertAdjacentHTML(
    'beforeend',
    (gv
      ? '<section class="hop"><div class="hang">' +
        chon('chuong', 'Chương mặc định', chuong) +
        nut('them-cau', '+ Thêm câu hỏi', true) +
        nut('mo-tep', '<i class="bi bi-cloud-arrow-up"></i> Nhập Word / Excel') +
        '</div><div id="sua"></div><div id="nhap-kho" hidden></div></section>'
      : '') +
      '<section class="hop ma-tran"><details><summary><i class="bi bi-grid-3x3-gap"></i> ' +
      (gv ? 'Tạo đề từ ma trận' : 'Quản lý ma trận chuẩn') +
      '</summary>' +
      (gv
        ? '<p>Chọn mẫu chuẩn của bộ môn hoặc tùy chỉnh riêng cho đề đang soạn.</p>'
        : '<p>Ma trận chuẩn dùng chung cho giáo viên của môn này. Có thể lưu trước khi có đủ câu hỏi.</p>') +
      '<div class="hang">' +
      chon('mau', 'Ma trận', [[0, gv ? 'Tùy chỉnh cho đề này' : 'Tạo mới'], ...dsMau]) +
      nhap('ten-mau', gv ? 'Tên đề mới' : 'Tên ma trận chuẩn') +
      (toi.role === 'GiaoVien'
        ? chon(
            'che-do',
            'Khi tạo đề',
            them
              ? [
                  ['them', 'Bổ sung vào đề hiện tại'],
                  ['thay', 'Thay danh sách hiện tại'],
                  ['moi', 'Tạo đề mới'],
                ]
              : [['moi', 'Tạo đề mới']],
          )
        : '') +
      '</div><div id="o"></div><div class="hang">' +
      nut('them-o', '+ Thêm dòng') +
      (gv ? nut('tao', 'Tạo từ ma trận', true) : nut('luu-mau', 'Lưu ma trận chuẩn', true)) +
      '</div><p id="tong"></p></details></section>' +
      '<section class="hop ds-kho"><strong>' +
      (gv ? 'Câu hỏi cá nhân và dùng chung' : 'Kiểm duyệt câu hỏi') +
      '</strong><div class="hang loc-kho">' +
      nhap('tim', 'Tìm nội dung') +
      chon('loc-tt', 'Trạng thái', [
        ['', 'Tất cả'],
        ['Pending', 'Chờ duyệt'],
        ['Shared', 'Dùng chung'],
        ...(gv ? [['Private', 'Cá nhân']] : []),
      ]) +
      chon('loc-c', 'Chương', tatCa.concat(chuong)) +
      nut('bo-loc', '<i class="bi bi-funnel"></i> Bộ lọc khác') +
      nut('xoa-loc', 'Xóa lọc') +
      '</div><div class="hang" hidden id="loc-them">' +
      chon('loc-k', 'Độ khó', tatCa.concat(kho)) +
      chon('loc-l', 'Loại', tatCa.concat(loai)) +
      chon('co-trang', 'Số câu mỗi trang', [
        [20, 20],
        [50, 50],
        [100, 100],
      ]) +
      '</div><div id="ds"></div><div class="hang">' +
      nut('lui', '← Trang trước') +
      '<span id="stt-trang"></span>' +
      nut('tiep', 'Trang sau →') +
      '</div><div class="hang">' +
      (toi.role === 'GiaoVien'
        ? nut('chon-cau', them ? 'Thêm vào đề' : 'Soạn đề từ câu đã chọn', true)
        : '') +
      '</div><div id="sinh"></div></section>',
  );
  if (gv && !them) {
    $('chuong').closest('.hang').prepend($('mon-kho').closest('label'));
    $('chon-mon').hidden = true;
  }
  if (gv) $('sua').insertAdjacentHTML('beforebegin',
    '<small class="ghi-chu-kho">Điểm được đặt khi soạn đề hoặc tạo ma trận.</small>');
  $('tim').placeholder = 'Nhập từ khóa câu hỏi…';
  const loc = $('loc-them');
  $('bo-loc').setAttribute('aria-expanded', 'false');
  $('bo-loc').onclick = () => {
    loc.hidden = !loc.hidden;
    $('bo-loc').setAttribute('aria-expanded', String(!loc.hidden));
  };
  bam('xoa-loc', () => {
    clearTimeout(tre);
    $('tim').value = '';
    loc.closest('section').querySelectorAll('select').forEach(el => el.selectedIndex = 0);
    return nap(1);
  });
  const daChon = new Set();
  let lan = 0,
    tre;
  async function nap(so) {
    if (!dangMo()) return;
    const luot = ++lan;
    const dieuKien = {
      trang: so,
      co: $('co-trang').value,
      chuong: $('loc-c').value,
      loai: $('loc-l').value === '0' ? '' : $('loc-l').value,
      kho: $('loc-k').value === '0' ? '' : $('loc-k').value,
      trangThai: $('loc-tt').value,
      tim: $('tim').value.trim(),
    };
    const r = await API.get(url + taoTruyVan(dieuKien));
    if (luot !== lan || !dangMo()) return;
    trang = r;
    ve();
  }
  const chonCau = (ids) => API.post(url + '/chon', ids);
  $('lui').onclick = () => nap(trang.trang - 1).catch((e) => GiaoDien.baoLoi(e.message));
  $('tiep').onclick = () => nap(trang.trang + 1).catch((e) => GiaoDien.baoLoi(e.message));
  function capNhatChon() {
    if (!gv) return;
    $('so-chon').textContent = 'Đã chọn ' + daChon.size;
    $('chon-cau').disabled = !daChon.size;
  }
  function ve() {
    const rows = trang.cau;
    const soTrang = Math.max(1, Math.ceil(trang.tong / +$('co-trang').value));
    $('stt-trang').textContent = 'Trang ' + trang.trang + ' / ' + soTrang;
    $('lui').disabled = trang.trang <= 1;
    $('tiep').disabled = trang.trang >= soTrang;
    $('ds').innerHTML =
      '<p>' +
      rows.length +
      ' / ' +
      trang.tong +
      ' câu' +
      (gv ? ' · <span id="so-chon" aria-live="polite"></span>' : '') +
      '</p>' +
      bang(
        [gv ? 'Chọn' : 'Người gửi', 'Nội dung', 'Chương', 'Phân loại', 'Đã dùng', 'Thao tác'],
        rows.map((x) => {
          const id = x.id,
            mine = x.nguoi === toi.id;
          return [
            gv
              ? '<input aria-label="Câu ' +
                id +
                '" type="checkbox" data-id="' +
                id +
                '" ' +
                (daChon.has(id) ? 'checked' : '') +
                '>'
              : esc(x.tac_gia),
            '<details><summary>#' +
              id +
              ' · ' +
              esc(x.tom_tat.startsWith('@DT1:') ? 'Câu có nội dung nâng cao' : x.tom_tat.slice(0, 110)) +
              '</summary><div id="noi-dung-' +
              id +
              '">Đang tải…</div></details>',
            esc(x.ten),
            ten(kho, x.do_kho) + '<br>' + trangThai[x.trang_thai],
            x.da_dung,
            gv && mine && x.trang_thai === 'Private'
              ? nut('s' + id, 'Sửa') + nut('a' + id, 'Lưu trữ') + nut('p' + id, 'Gửi duyệt')
              : !gv && x.trang_thai === 'Pending'
                ? mine
                  ? 'Không thể tự duyệt'
                  : nut('d' + id, 'Duyệt', true) + nut('t' + id, 'Trả lại')
                : '—',
          ];
        }),
      );
    capNhatChon();
    if (!rows.length) $('ds').insertAdjacentHTML('beforeend', '<p class="trong">Không có câu hỏi phù hợp. Hãy thử thay đổi bộ lọc.</p>');
    for (const x of rows) {
      const body = $('noi-dung-' + x.id);
      body.parentElement.ontoggle = async (ev) => {
        if (!ev.currentTarget.open || body.dataset.done) return;
        try {
          const [q] = await chonCau([x.id]);
          body.innerHTML =
            '<pre>' +
            esc(rut(q.content)) +
            '</pre>' +
            q.options.map((a) => '<p>' + (a.isCorrect ? '✓ ' : '') + esc(rut(a.content)) + '</p>').join('');
          body.dataset.done = '1';
        } catch (e) {
          body.textContent = e.message;
        }
      };
      if ($('s' + x.id)) bam('s' + x.id, async () => sua({ ...x, cau: (await chonCau([x.id]))[0] }));
      for (const [key, den] of Object.entries({ a: 'Archived', p: 'Pending', d: 'Shared', t: 'Private' })) {
        const id = key + x.id;
        if ($(id))
          bam(id, async () => {
            if (
              !(await GiaoDien.xacNhan({
                title: $(id).textContent + ' câu #' + x.id + '?',
                message: x.tom_tat.slice(0, 120),
              }))
            )
              return;
            await API.put(url + '/cau/' + x.id + '?den=' + den + '&lan=' + x.lan);
            if (den === 'Archived') daChon.delete(x.id);
            await nap(trang.trang);
            GiaoDien.thanhCong(
              {
                Archived: 'Đã lưu trữ câu hỏi',
                Pending: 'Đã gửi duyệt',
                Shared: 'Đã duyệt vào ngân hàng dùng chung',
                Private: 'Đã trả lại cho giáo viên',
              }[den],
            );
          });
      }
    }
  }
  $('ds').onchange = (e) => {
    const id = +e.target.dataset.id;
    if (id) {
      if (e.target.checked) daChon.add(id);
      else daChon.delete(id);
      capNhatChon();
    }
  };
  for (const id of ['tim', 'loc-tt', 'loc-c', 'loc-k', 'loc-l', 'co-trang'])
    $(id).oninput = () => {
      lan++;
      clearTimeout(tre);
      tre = setTimeout(() => nap(1).catch((e) => GiaoDien.baoLoi(e.message)), id === 'tim' ? 250 : 0);
    };
  ve();
  function sua(x = {}, capNhat) {
    const q = x.cau || { options: [] };
    const vuot = q.options.length > 4;
    $('sua').innerHTML =
      (vuot ? '<p class="loi">Câu cũ có hơn 4 lựa chọn. Hãy chỉnh lại A–D và chọn đáp án đúng trước khi lưu. Các lựa chọn sau sẽ được bỏ khi lưu.</p>' +
        q.options.slice(4).map(a => '<p>' + (a.isCorrect ? '✓ ' : '') + esc(rut(a.content)) + '</p>').join('') : '') +
      '<label>Nội dung<textarea class="form-control" id="nd"></textarea></label><div class="hang">' +
      chon('c-ch', 'Chương', chuong) +
      chon('loai', 'Loại', loai) +
      chon('kho-c', 'Độ khó', kho) +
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
    $('loai').value = q.questionType || 'MultipleChoice';
    $('kho-c').value = q.difficulty || 'Medium';
    $('giu').checked = !!q.khoaTron;
    $('dung').value = Math.max(
      0,
      q.options.findIndex((a) => a.isCorrect),
    );
    if (vuot) $('dung').selectedIndex = -1;
    $('loai').onchange = () => ($('da').hidden = $('loai').value === 'Essay');
    $('loai').onchange();
    $('nd').focus();
    bam('bo', () => $('sua').replaceChildren());
    bam('ghi', async () => {
      const options = dsChu
        .map((_, i) => ({ content: $('a' + i).value.trim(), isCorrect: i === +$('dung').value }))
        .filter((a) => a.content);
      if (!$('da').hidden && (options.length < 2 || options.some((_, i) => !$('a' + i).value.trim()) ||
          !options.some(a => a.isCorrect)))
        throw Error('Nhập 2–4 lựa chọn liên tiếp từ A đến D và chọn một đáp án đúng.');
      const dong = {
        id: x.id || 0,
        lan: x.lan || 0,
        chuong: +$('c-ch').value,
        cau: {
          content: $('nd').value.trim(),
          questionType: $('loai').value,
          difficulty: $('kho-c').value,
          khoaTron: $('giu').checked,
          options: $('da').hidden ? [] : options,
        },
      };
      if (capNhat) {
        const c = dong.cau;
        if (
          !c.content ||
          !dong.chuong ||
          !c.questionType ||
          !c.difficulty ||
          (c.questionType === 'MultipleChoice' &&
            (c.options.length < 2 || c.options.filter((a) => a.isCorrect).length !== 1))
        )
          throw Error('Kiểm tra nội dung, chương, độ khó và đáp án đúng.');
        $('sua').replaceChildren();
        capNhat(dong);
        return;
      }
      await API.post(url + '/cau', [dong]);
      await taiLai();
    });
  }
  if (gv) bam('them-cau', () => sua());
  function duaVao(cau) {
    if (!cau.length) throw Error('Chọn ít nhất một câu');
    if (cau.some(q => q.options.length > 4))
      throw Error('Có câu cũ vượt quá 4 đáp án. Hãy sửa câu đó hoặc bỏ chọn trước khi đưa vào đề.');
    if (them) return them(cau);
    sessionStorage.setItem('exam-draft:' + toi.id + ':pick', JSON.stringify({ mon, cau }));
    location.assign('/giaovien/soan-de.html?chon=1');
  }
  if ($('chon-cau')) bam('chon-cau', async () => duaVao(await chonCau([...daChon])));
  if (gv) {
    const vung = $('nhap-kho');
    $('mo-tep').setAttribute('aria-expanded', 'false');
    $('mo-tep').onclick = () => {
      vung.hidden = !vung.hidden;
      $('mo-tep').setAttribute('aria-expanded', String(!vung.hidden));
      if (!vung.hasChildNodes()) moNhapTep(vung, null, null, null, { url, xem: docKho });
    };
    async function docKho(rows, conHieuLuc) {
      const truoc = $('xem-tep');
      let luot = 0;
      async function xemNhap() {
        const lan = ++luot;
        truoc.replaceChildren();
        const trung = await API.post(
          url + '/trung',
          rows.map((x) => x.cau.content),
        );
        if (!dangMo() || !conHieuLuc() || lan !== luot) return;
        const names = new Set(trung.map((i) => rows[i].cau.content.trim().toLowerCase()));
        const valid = [];
        truoc.innerHTML =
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
          truoc.insertAdjacentHTML('beforeend', nut('nhap-thang', 'Đưa vào đề, không lưu kho'));
          bam('nhap-thang', () => duaVao(valid.map(({ cau }) => ({ ...cau, score: 1 }))));
        }
        rows.forEach((x, i) =>
          bam('sua-dong' + i, () =>
            sua(
              { ...x, chuong: chuong.find((c) => c[1].toLowerCase() === x.chuong.toLowerCase())?.[0] },
              (d) => {
                rows[i] = { ...d, chuong: ten(chuong, d.chuong) };
                xemNhap().catch((e) => GiaoDien.baoLoi(e.message));
                truoc.scrollIntoView();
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
      $('chuong').onchange = () => {
        if (conHieuLuc()) xemNhap().catch(e => GiaoDien.baoLoi(e.message));
      };
      await xemNhap();
    }
  }
  let stt = 0;
  function dong() {
    return [...$('o').children].map((row) => {
      const [chuong, doKho, loai, so, diem] = [...row.querySelectorAll('select,input')].map((x) => x.value);
      return { chuong: +chuong, doKho, loai, so: +so, diem: +diem };
    });
  }
  function tong() {
    const ds = dong();
    $('tong').textContent =
      ds.reduce((a, x) => a + x.so, 0) +
      ' câu · ' +
      ds.reduce((a, x) => a + x.so * x.diem, 0).toFixed(2) +
      ' điểm' +
      (ds.some(x => !x.doKho) ? ' · Mẫu cũ cần chọn độ khó cho từng dòng.' : '');
    $(gv ? 'tao' : 'luu-mau').disabled = !ds.length || ds.some(x => !x.doKho);
    $('sinh').replaceChildren();
  }
  function themDong(o) {
    const k = 'mt' + ++stt;
    const row = document.createElement('div');
    row.className = 'hang';
    row.innerHTML =
      chon(k + 'c', 'Chương', chuong) +
      chon(k + 'k', 'Độ khó', o && !o.doKho ? [['', 'Chọn độ khó'], ...kho] : kho) +
      chon(k + 'l', 'Loại', loai) +
      nhap(k + 's', 'Số câu', o?.so ?? 1, 'number') +
      nhap(k + 'd', 'Điểm/câu', o?.diem ?? 1, 'number') +
      nut(k + 'x', 'Xóa');
    $('o').append(row);
    if (o) {
      $(k + 'c').value = o.chuong;
      $(k + 'k').value = o.doKho || '';
      if (o.doKho) $(k + 'k').dataset.coDoKho = '1';
      $(k + 'l').value = o.loai;
    }
    bam(k + 'x', () => {
      row.remove();
      tong();
    });
    tong();
  }
  $('o').oninput = tong;
  const mauChon = () => mauTheoId.get(+$('mau').value);
  $('mau').onchange = () => {
    const m = mauChon();
    $('o').replaceChildren();
    $('sinh').replaceChildren();
    $('ten-mau').value = m?.ten || '';
    if (m) (m.noiDung.dong ?? m.noiDung).forEach(themDong);
    else themDong();
    if (!gv) $('luu-mau').textContent = m?.noiDung.chuan ? 'Cập nhật ma trận chuẩn' : 'Lưu ma trận chuẩn';
    const khoaMau = gv && !!m?.noiDung.chuan;
    $('them-o').hidden = khoaMau;
    $('o')
      .querySelectorAll('select,input,button')
      .forEach((el) => {
        // Với mẫu chuẩn cũ, chỉ cho phép chọn độ khó còn thiếu cho lần tạo đề này.
        el.disabled = khoaMau && !(el.id.endsWith('k') && !el.dataset.coDoKho);
      });
  };
  $('mau').onchange();
  bam('them-o', () => themDong());
  if (!gv) {
    bam('luu-mau', async () => {
      const ten = $('ten-mau').value.trim();
      if (!ten) throw Error('Nhập tên ma trận chuẩn');
      const m = mauChon();
      const capNhat = m?.noiDung.chuan;
      const body = { ten, dong: dong(), id: capNhat ? m.id : 0, lan: capNhat ? m.noiDung.lan : 0 };
      if (
        !(await GiaoDien.xacNhan({
          title: capNhat ? 'Cập nhật ma trận chuẩn?' : 'Lưu ma trận chuẩn?',
          message: 'Giáo viên trong bộ môn sẽ sử dụng được mẫu “' + ten + '”.',
          confirmText: 'Lưu',
        }))
      )
        return;
      const r = await API.post(url + '/ma-tran-chuan', body);
      if (!dangMo()) return;
      mauTheoId.set(r.id, { id: r.id, ten, noiDung: { chuan: true, lan: body.lan + 1, dong: body.dong } });
      if (!capNhat) $('mau').add(new Option('', r.id));
      $('mau').value = r.id;
      $('mau').selectedOptions[0].text = 'Chuẩn · ' + ten;
      $('mau').onchange();
      GiaoDien.thanhCong('Đã lưu ma trận chuẩn');
    });
    return;
  }
  async function sinh() {
    const cheDo = $('che-do')?.value || 'moi';
    const loaiTru =
      cheDo === 'them'
        ? lay()
            .questions.map((q) => q.nguon)
            .filter(Boolean)
        : [];
    const tenMau = $('ten-mau').value.trim();
    const chiTiet = dong();
    const cau = await API.post(url + '/ma-tran', { ten: tenMau, dong: chiTiet, luu: false, loaiTru });
    if (!dangMo()) return;
    const diem = cau.reduce((a, x) => a + Math.round(x.score * 100), 0) / 100;
    const nhan = { moi: 'Lưu thành đề mới', thay: 'Thay danh sách câu', them: 'Bổ sung vào đề' };
    $('sinh').innerHTML =
      '<h3>Đề sinh từ ma trận · ' +
      cau.length +
      ' câu · ' +
      diem +
      ' điểm</h3>' +
      bang(
        ['Câu', 'Nội dung', 'Điểm'],
        cau.map((x, i) => [i + 1, esc(rut(x.content)), x.score]),
      ) +
      (toi.role === 'GiaoVien' ? nut('dua', nhan[cheDo], true) : '');
    if ($('dua'))
      bam('dua', async () => {
        if (cheDo === 'moi') {
          const title = tenMau || 'Đề từ ma trận · ' + new Date().toLocaleDateString('vi-VN');
          const de = await API.post('/api/exams', {
            title,
            subjectId: mon,
            questions: cau,
            totalScore: diem,
            examType: 'Mixed',
            durationMinutes: 60,
          });
          $('dua').replaceWith(
            Object.assign(document.createElement('a'), {
              href: '/giaovien/soan-de.html?id=' + de.id,
              className: 'btn',
              textContent: 'Mở đề mới ' + de.code,
              target: them ? '_blank' : '_self',
              rel: 'noopener',
            }),
          );
          return;
        }
        if (
          cheDo === 'thay' &&
          lay().questions.length &&
          !(await GiaoDien.xacNhan({
            title: 'Thay danh sách câu hỏi?',
            message: 'Các câu hiện tại sẽ được thay bằng ' + cau.length + ' câu mới.',
            focusCancel: true,
          }))
        )
          return;
        them(cau, cheDo);
      });
    $('sinh').scrollIntoView();
  }
  bam('tao', sinh);
}
