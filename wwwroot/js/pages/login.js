// Đã đăng nhập rồi thì vào thẳng trang chủ
if (Auth.isLoggedIn()) location.replace('/home.html');

const emailInput = document.getElementById('email');
const passwordInput = document.getElementById('password');
const errorBox = document.getElementById('error');
const errorText = document.getElementById('error-text');
const submitBtn = document.getElementById('submit-btn');

function showError(message) {
  errorText.textContent = message;
  errorBox.classList.remove('hidden');
}

document.getElementById('login-form').addEventListener('submit', async (e) => {
  e.preventDefault();
  errorBox.classList.add('hidden');

  const email = emailInput.value.trim();
  const password = passwordInput.value;
  if (!email || !password) {
    showError('Vui lòng nhập email và mật khẩu');
    if(!password) UI.fieldError('password','Nhập mật khẩu của bạn');
    if(!email) UI.fieldError('email','Nhập địa chỉ email');
    return;
  }

  UI.setLoading(submitBtn, true, 'Đang đăng nhập...');
  try {
    // auth: false = không gắn token cũ (nếu có) vào yêu cầu đăng nhập
    const result = await api('POST', '/api/auth/login', { email, password }, { auth: false });
    Auth.save(result);
    location.href = result.user.mustChangePassword ? '/change-password.html' : '/home.html';
  } catch (err) {
    showError(err.message);
    UI.setLoading(submitBtn, false);
  }
});
