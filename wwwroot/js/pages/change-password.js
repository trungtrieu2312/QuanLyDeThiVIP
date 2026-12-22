const user = Layout.init({ title: 'Đổi mật khẩu' });
if (user) {
  if (user.mustChangePassword) {
    document.getElementById('force-notice').classList.remove('hidden');
  }

  const submitBtn = document.getElementById('submit-btn');

  document.getElementById('pw-form').addEventListener('submit', async (e) => {
    e.preventDefault();

    const current = document.getElementById('current').value;
    const newPw = document.getElementById('new').value;
    const confirmPw = document.getElementById('confirm').value;

    if (!current) return UI.fieldError('current', 'Vui lòng nhập mật khẩu hiện tại');
    if (newPw.length < 6) return UI.fieldError('new', 'Mật khẩu mới tối thiểu 6 ký tự');
    if (newPw === current) return UI.fieldError('new', 'Mật khẩu mới phải khác mật khẩu hiện tại');
    if (newPw !== confirmPw) return UI.fieldError('confirm', 'Nhập lại mật khẩu mới chưa khớp');

    UI.setLoading(submitBtn, true);
    try {
      await API.put('/api/auth/change-password', { currentPassword: current, newPassword: newPw });
      Auth.updateUser({ mustChangePassword: false });
      UI.success('Đổi mật khẩu thành công');
      setTimeout(() => (location.href = '/home.html'), 1200);
    } catch (err) {
      UI.error(err.message);
      UI.setLoading(submitBtn, false);
    }
  });
}
