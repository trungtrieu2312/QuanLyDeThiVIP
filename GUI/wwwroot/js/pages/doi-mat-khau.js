const nguoiDung = BoCuc.khoiTao({ title: 'Đổi mật khẩu' });
if (nguoiDung) {
  if (nguoiDung.mustChangePassword) {
    document.getElementById('force-notice').classList.remove('hidden');
  }

  const nutGui = document.getElementById('submit-btn');

  document.getElementById('pw-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const hienTai = document.getElementById('current').value;
    const matKhauMoi = document.getElementById('new').value;
    const xacNhanMatKhau = document.getElementById('confirm').value;

    if (!hienTai) return GiaoDien.loiTruong('current', 'Vui lòng nhập mật khẩu hiện tại');
    if (matKhauMoi.length < 6) return GiaoDien.loiTruong('new', 'Mật khẩu mới tối thiểu 6 ký tự');
    if (matKhauMoi === hienTai) return GiaoDien.loiTruong('new', 'Mật khẩu mới phải khác mật khẩu hiện tại');
    if (matKhauMoi !== xacNhanMatKhau) return GiaoDien.loiTruong('confirm', 'Nhập lại mật khẩu mới chưa khớp');

    GiaoDien.datTrangThaiTai(nutGui, true);
    try {
      await API.put('/api/auth/change-password', { currentPassword: hienTai, newPassword: matKhauMoi });
      XacThuc.capNhatNguoiDung({ mustChangePassword: false });
      GiaoDien.thanhCong('Đổi mật khẩu thành công');
      setTimeout(() => (location.href = '/trang-chu.html'), 1200);
    } catch (loiGapPhai) {
      GiaoDien.baoLoi(loiGapPhai.message);
      GiaoDien.datTrangThaiTai(nutGui, false);
    }
  });
}
