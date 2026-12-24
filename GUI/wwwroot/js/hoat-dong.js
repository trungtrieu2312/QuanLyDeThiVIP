export const cacTrang = {
  Admin: '/admin/de-thi.html',
  GiaoVien: '/giaovien/de-thi.html',
  TruongBoMon: '/truongbomon/duyet-de.html',
  KhaoThi: '/khaothi/in-de.html'
};
const cacTuyen = {
  Admin: '/api/admin/history?page=1&pageSize=20',
  GiaoVien: '/api/exams',
  TruongBoMon: '/api/reviews',
  KhaoThi: '/api/printing'
};
export async function hoatDong(vaiTro) {
  const duLieu = await API.get(cacTuyen[vaiTro]);
  const cacDong = vaiTro === 'Admin' ? duLieu.items : duLieu;
  return (cacDong || [])
    .map((e) => ({
      title: e.examTitle || e.title,
      action: e.action,
      status: vaiTro === 'Admin' ? e.toStatus : e.status,
      person: vaiTro === 'Admin' ? e.performerName : e.creatorName,
      subject: e.subjectName,
      date: e.updatedAt || e.createdAt,
      href: `${cacTrang[vaiTro]}?open=${Number(e.examId || e.id)}`
    }))
    .sort((a, b) => new Date(b.date) - new Date(a.date));
}
