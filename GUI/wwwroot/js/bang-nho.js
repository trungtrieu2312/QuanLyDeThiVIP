// Dùng cùng tiêu đề cho các hàng khi bảng chuyển thành thẻ trên điện thoại.
for (const bang of document.querySelectorAll('main.du-lieu table')) {
  const nhan = Array.from(bang.querySelectorAll('th'), (o) => o.textContent.trim());
  const ganNhan = () => {
    for (const dong of bang.tBodies[0].rows)
      Array.from(dong.cells).forEach((o, i) => (o.dataset.nhan = nhan[i] || ''));
  };
  new MutationObserver(ganNhan).observe(bang.tBodies[0], { childList: true });
  ganNhan();
}
