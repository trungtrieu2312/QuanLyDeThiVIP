export const pages = {
  Admin: '/admin/exams.html',
  GiaoVien: '/giaovien/exams.html',
  TruongBoMon: '/truongbomon/reviews.html',
  KhaoThi: '/khaothi/printing.html'
};
const routes = {
  Admin: '/api/admin/history?page=1&pageSize=20',
  GiaoVien: '/api/exams',
  TruongBoMon: '/api/reviews',
  KhaoThi: '/api/printing'
};
export async function activity(role) {
  const data = await API.get(routes[role]);
  const rows = role === 'Admin' ? data.items : data;
  return (rows || [])
    .map((e) => ({
      title: e.examTitle || e.title,
      action: e.action,
      status: role === 'Admin' ? e.toStatus : e.status,
      person: role === 'Admin' ? e.performerName : e.creatorName,
      subject: e.subjectName,
      date: e.updatedAt || e.createdAt,
      href: `${pages[role]}?open=${Number(e.examId || e.id)}`
    }))
    .sort((a, b) => new Date(b.date) - new Date(a.date));
}
