if (BoCuc.khoiTao({ title: 'Khoa', roles: ['Admin'] })) khoiTao();

function khoiTao() {
  const lay = (id) => document.getElementById(id);
  const chu = GiaoDien.maHoaHtml;
  let cacKhoa = [],
    maDangSua;
  const phanTrang = danhMuc(['ma', 'ten', 'soBoMon', 'soGiaoVien', 'soDe', 'hoatDong'], hienThi);
  async function tai() {
    try {
      cacKhoa = await API.get('/api/khoa');
      hienThi();
    } catch (loi) {
      lay('summary').textContent = loi.message;
    }
  }
  function hienThi() {
    const tu = lay('kw').value.trim().toLowerCase(),
      loc = lay('f-status').value;
    const ketQua = cacKhoa.filter(
      (k) => (k.ma + ' ' + k.ten).toLowerCase().includes(tu) && (!loc || k.hoatDong === (loc === 'active'))
    );
    lay('summary').textContent = ketQua.length + ' khoa · Thống kê theo bộ môn trực thuộc';
    lay('rows').innerHTML =
      phanTrang(ketQua)
        .map(
          (k) => `<tr><td><b>${chu(k.ma)}</b></td><td>${chu(k.ten)}</td>
  <td>${k.soBoMon}</td><td>${k.soGiaoVien}</td><td>${k.soDe}</td>
  <td><span class="badge badge-${k.hoatDong ? 'green' : 'gray'}">${k.hoatDong ? 'Hoạt động' : 'Đã ẩn'}</span></td>
  <td class="actions"><button class="btn-icon" data-sua="${k.id}" title="Sửa khoa"><i class="bi bi-pencil-square"></i></button>
  <button class="btn-icon" data-doi="${k.id}" title="${k.hoatDong ? 'Ẩn' : 'Kích hoạt'} khoa"><i class="bi bi-eye${k.hoatDong ? '-slash' : ''}"></i></button></td></tr>`
        )
        .join('') || '<tr><td colspan="7" class="empty">Không có khoa phù hợp</td></tr>';
  }
  function mo(k) {
    maDangSua = k?.id;
    lay('dm-title').textContent = k ? 'Sửa khoa' : 'Thêm khoa';
    lay('d-code').value = k?.ma || '';
    lay('d-name').value = k?.ten || '';
    GiaoDien.moHopThoai('dept-modal');
    lay('d-code').focus();
  }
  lay('kw').oninput = hienThi;
  lay('f-status').onchange = hienThi;
  lay('add-btn').onclick = () => mo();
  lay('rows').onclick = async (e) => {
    const nut = e.target.closest('button')?.dataset;
    if (!nut) return;
    const k = cacKhoa.find((k) => k.id === Number(nut.sua || nut.doi));
    if (!k) return;
    if (nut.sua) return mo(k);
    if (await GiaoDien.xacNhan({ title: k.hoatDong ? 'Ẩn khoa' : 'Kích hoạt khoa', message: k.ten })) {
      try {
        await API.put('/api/khoa/' + k.id + '/hoat-dong', !k.hoatDong);
        await tai();
      } catch (loi) {
        GiaoDien.baoLoi(loi.message);
      }
    }
  };
  lay('dept-form').onsubmit = async (e) => {
    e.preventDefault();
    const duLieu = { ma: lay('d-code').value.trim(), ten: lay('d-name').value.trim() };
    if (!duLieu.ma || !duLieu.ten) return GiaoDien.baoLoi('Nhập mã và tên khoa');
    lay('dm-submit').disabled = true;
    try {
      if (maDangSua) await API.put('/api/khoa/' + maDangSua, duLieu);
      else await API.post('/api/khoa', duLieu);
      GiaoDien.dongHopThoai('dept-modal');
      await tai();
      GiaoDien.thanhCong('Đã lưu khoa');
    } catch (loi) {
      GiaoDien.baoLoi(loi.message);
    } finally {
      lay('dm-submit').disabled = false;
    }
  };
  tai();
}
