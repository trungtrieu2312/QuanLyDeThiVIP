import { $, esc, nut, chon, nhap, bam, tai, bang } from './cong-cu.js';
const toi = BoCuc.khoiTao({ title: 'Tiến độ và báo cáo' });
if (toi) khoiTao().catch((e) => GiaoDien.baoLoi(e.message));
async function khoiTao() {
  const { mon, gv, dot } = await API.get('/api/bao-cao/loc');
  const tatCa = [[0, 'Tất cả']];
  const cap = (list, key, ten) => [...new Map(list.map((x) => [x[key], x[ten]]))];
  const giao = ['Admin', 'TruongBoMon'].includes(toi.role);
  $('cong-cu').innerHTML =
    '<div class="hop"><div class="hang">' +
    chon('khoa', 'Khoa', tatCa.concat(cap(mon, 'khoa_id', 'khoa'))) +
    chon('bm', 'Bộ môn', tatCa.concat(cap(mon, 'department_id', 'bo_mon'))) +
    chon('mon', 'Môn', tatCa.concat(cap(mon, 'id', 'name'))) +
    chon(
      'dot',
      'Đợt thi',
      tatCa.concat(dot.map((d) => [d.id, d.name + ' · ' + d.academic_year + ' HK' + d.semester])),
    ) +
    chon('gv', 'Giáo viên', tatCa.concat(cap(gv, 'id', 'full_name'))) +
    nut('xem', 'Xem báo cáo', true) +
    nut('xuat', 'Xuất Excel') +
    '</div>' +
    (giao
      ? '<details><summary>Giao hoặc cập nhật chỉ tiêu</summary><p>Chọn một môn, đợt thi và giáo viên ở trên. Nếu đã giao, thao tác này cập nhật chỉ tiêu và hạn nộp.</p><div class="hang">' +
        nhap('so', 'Số đề', 1, 'number') +
        nhap('han', 'Hạn nộp', '', 'date') +
        nut('giao', 'Lưu phân công', true) +
        '</div></details>'
      : '') +
    '</div><div id="ketqua" class="hop"></div>';
  const loc = () => Object.fromEntries(['mon', 'dot', 'gv', 'bm', 'khoa'].map((id) => [id, +$(id).value]));
  async function xem() {
    const data = await API.get('/api/bao-cao' + taoTruyVan(loc()));
    $('ketqua').innerHTML =
      chon(
        'sheet',
        'Loại báo cáo',
        Object.keys(data).map((x) => [x, x]),
      ) + '<div id="bang"></div>';
    $('sheet').onchange = () => {
      const ds = data[$('sheet').value];
      $('bang').innerHTML = ds.length
        ? bang(
            Object.keys(ds[0]),
            ds.map((r) =>
              Object.values(r).map((x) =>
                esc(GiaoDien.STATUS[x]?.text || String(x ?? '').replace(/T00:00:00$/, '')),
              ),
            ),
          )
        : '<p>Chưa có dữ liệu phù hợp.</p>';
    };
    $('sheet').onchange();
  }
  bam('xem', xem);
  bam('xuat', () => tai('/api/bao-cao' + taoTruyVan({ ...loc(), excel: true }), 'Bao-cao.xlsx'));
  if (giao)
    bam('giao', async () => {
      const { mon, dot, gv } = loc();
      if (!mon || !dot || !gv || !$('han').value) throw Error('Chọn môn, đợt, giáo viên và hạn nộp');
      if (
        !(await GiaoDien.xacNhan({
          title: 'Lưu phân công?',
          message:
            $('gv').selectedOptions[0].text +
            ' · ' +
            $('mon').selectedOptions[0].text +
            ' · ' +
            $('so').value +
            ' đề',
        }))
      )
        return;
      await API.post('/api/bao-cao', { mon, dot, nguoi: gv, so: +$('so').value, han: $('han').value });
      await xem();
    });
  await xem();
}
