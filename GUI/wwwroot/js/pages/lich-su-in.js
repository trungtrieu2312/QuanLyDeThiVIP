const lay = (id) => document.getElementById(id),
  chu = GiaoDien.maHoaHtml;
let trang = 1,
  luot = 0;
async function tai(soTrang) {
  const lan = ++luot;
  try {
    const ketQua = await API.get(
      '/api/lich-su-in' + taoTruyVan({ trang: soTrang, tuKhoa: lay('tu').value.trim() })
    );
    if (lan !== luot) return;
    trang = soTrang;
    lay('dong').innerHTML =
      ketQua.danhSach
        .map(
          (d) => `<tr><td>${GiaoDien.dinhDangNgayGio(d.luc, true)}</td>
  <td><b>${chu(d.ma)}</b> ${d.ban ? '· PDF V' + d.ban : ''}<div class="text-muted">${chu(d.ten)}</div></td>
  <td>${chu(d.nguoi)}</td><td><span class="badge badge-blue">${d.loai === 'Print' ? 'Mở để in' : 'Xuất PDF'}</span></td>
  <td>${d.soBan}</td><td>${chu(d.lyDo || '—')}</td></tr>`
        )
        .join('') || '<tr><td colspan="6" class="empty">Không có lượt in phù hợp</td></tr>';
    lay('trang').textContent = 'Trang ' + trang;
    lay('truoc').disabled = trang === 1;
    lay('sau').disabled = !ketQua.conTiep;
  } catch (loi) {
    GiaoDien.baoLoi(loi.message);
  }
}
if (BoCuc.khoiTao({ title: 'Lịch sử in', roles: ['Admin', 'KhaoThi'] })) {
  lay('tu').oninput = GiaoDien.triHoan(() => tai(1));
  lay('truoc').onclick = () => tai(trang - 1);
  lay('sau').onclick = () => tai(trang + 1);
  tai(1);
}
