// Đã đăng nhập rồi thì vào thẳng trang chủ
if (XacThuc.daDangNhap()) location.replace('/trang-chu.html');

const oEmail = document.getElementById('email');
const oMatKhau = document.getElementById('password');
const hopLoi = document.getElementById('error');
const chuLoi = document.getElementById('error-text');
const nutGui = document.getElementById('submit-btn');

function hienLoi(thongBao) {
  chuLoi.textContent = thongBao;
  hopLoi.classList.remove('hidden');
}

document.getElementById('login-form').addEventListener('submit', async (e) => {
  e.preventDefault();
  hopLoi.classList.add('hidden');

  const email = oEmail.value.trim();
  const matKhau = oMatKhau.value;
  if (!email || !matKhau) {
    hienLoi('Vui lòng nhập email và mật khẩu');
    if (!matKhau) GiaoDien.loiTruong('password', 'Nhập mật khẩu của bạn');
    if (!email) GiaoDien.loiTruong('email', 'Nhập địa chỉ email');
    return;
  }

  GiaoDien.datTrangThaiTai(nutGui, true, 'Đang đăng nhập...');
  try {
    // auth: false = không gắn token cũ (nếu có) vào yêu cầu đăng nhập
    const ketQua = await goiApi('POST', '/api/auth/login', { email, password: matKhau }, { auth: false });
    XacThuc.luu(ketQua);
    location.href = ketQua.user.mustChangePassword ? '/doi-mat-khau.html' : '/trang-chu.html';
  } catch (loiGapPhai) {
    hienLoi(loiGapPhai.message);
    GiaoDien.datTrangThaiTai(nutGui, false);
  }
});
