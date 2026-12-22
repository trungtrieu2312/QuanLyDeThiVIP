const user = Layout.init({ title: 'Trang chủ' });
if (user) {
  document.getElementById('hello').textContent = 'Xin chào, ' + user.fullName;
  document.getElementById('role').textContent = ROLE_LABEL[user.role] || user.role;
  document.getElementById('sub').textContent = user.email || '';

  // Mỗi chức năng của vai trò là một thẻ
  document.getElementById('features').innerHTML = Layout.menuFor(user.role)
    .map((it) => {
      const inner = `
      <div class="feature-icon"><i class="bi bi-${it.icon}"></i></div>
      <div>
        <h3>${it.text}${it.ready ? '' : ' <span class="badge badge-gray">Sắp có</span>'}</h3>
        <p>${it.desc}</p>
      </div><i class="bi bi-arrow-up-right shortcut"></i>`;
      return it.ready
        ? `<a class="card feature" href="${it.href}">${inner}</a>`
        : `<div class="card feature disabled">${inner}</div>`;
    })
    .join('');
}
