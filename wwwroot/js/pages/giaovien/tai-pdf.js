import { ganTep, xemPdf } from '../../tai-lieu.js';
const toi = BoCuc.khoiTao({ title: 'Tải đề PDF', roles: ['GiaoVien'] });
const lay = (id) => document.getElementById(id),
  mau = lay('mau'),
  o = mau.elements;
let de,
  daSua = false;
if (toi)
  khoiTao().catch((loi) => {
    lay('don-vi').textContent = loi.message;
    mau.inert = true;
  });
async function khoiTao() {
  const id = Number(new URLSearchParams(location.search).get('id'));
  const giaoVien = await API.get('/api/auth/me');
  if (!giaoVien.departmentId) throw new Error('Tài khoản chưa có bộ môn.');
  const [donVi, mon, dot, cu] = await Promise.all([
    API.get('/api/departments/' + giaoVien.departmentId),
    API.get('/api/subjects?onlyActive=true&departmentId=' + giaoVien.departmentId),
    API.get('/api/exam-periods?onlyOpen=true'),
    id ? API.get('/api/exams/' + id) : null
  ]);
  lay('don-vi').textContent = [donVi.tenKhoa, donVi.name, giaoVien.fullName].join(' / ');
  mon.forEach((m) => o.mon.add(new Option(m.name, m.id)));
  dot.forEach((d) => o.dot.add(new Option(d.name + ' · ' + d.academicYear + ' · HK' + d.semester, d.id)));
  if (cu) {
    if (!cu.banPdf || !['Draft', 'NeedsRevision'].includes(cu.status))
      throw new Error('Đề này không thể thay tệp.');
    de = cu;
    lay('tieu-de').textContent = 'Tạo phiên bản mới · ' + de.code;
    o.tieuDe.value = de.title;
    o.mon.value = de.subjectId;
    o.dot.value = de.examPeriodId;
    o.phut.value = de.durationMinutes;
    o.diem.value = de.totalScore;
    o.loai.value = de.examType;
    o.ghiChu.value = de.notes || '';
    if (de.notes) o.ghiChu.closest('details').open = true;
    lay('trong').style.display = 'none';
    xemPdf(lay('cu'), de);
  }
  mau.oninput = () => (daSua = true);
  window.addEventListener('beforeunload', (e) => {
    if (daSua) {
      e.preventDefault();
      e.returnValue = '';
    }
  });
  for (const tep of [o.de, o.dapAn])
    tep.onchange = () => {
      daSua = true;
      const ten = tep.nextElementSibling;
      ten.textContent = tep === o.de ? 'Chọn hoặc thả tệp' : 'Không bắt buộc';
      const khung = lay('khung'),
        mo = lay('mo');
      lay('chon').replaceChildren();
      lay('trong').style.display = '';
      khung.hidden = mo.hidden = true;
      for (const truong of [o.de, o.dapAn]) {
        const file = truong.files[0];
        if (!file) continue;
        if (file.size > 20971520 || !file.name.toLowerCase().endsWith('.pdf')) {
          truong.value = '';
          GiaoDien.baoLoi('Chọn PDF tối đa 20 MB');
          continue;
        }
        truong.nextElementSibling.textContent = file.name + ' · ' + (file.size / 1048576).toFixed(2) + ' MB';
        if (truong === o.de && !o.tieuDe.value) o.tieuDe.value = file.name.slice(0, -4).slice(0, 200);
        const nut = document.createElement('button');
        nut.type = 'button';
        nut.className = 'btn btn-secondary';
        nut.textContent = truong === o.de ? 'Đề thi' : 'Đáp án';
        nut.onclick = () => {
          for (const n of lay('chon').children) n.classList.toggle('btn-secondary', n !== nut);
          lay('trong').style.display = 'none';
          ganTep(khung, new Blob([file], { type: 'application/pdf' }), mo);
        };
        lay('chon').append(nut);
        if (truong === tep || khung.hidden) nut.click();
      }
    };
  mau.onsubmit = async (e) => {
    e.preventDefault();
    if (mau.inert) return;
    const gui = e.submitter === lay('gui'),
      duLieu = new FormData(mau);
    if (de) {
      duLieu.set('id', de.id);
      duLieu.set('phienBan', de.phienBan);
    }
    mau.inert = true;
    lay('bao').textContent = 'Đang kiểm tra và lưu PDF…';
    let daLuu = false;
    try {
      de = await API.post('/api/tai-lieu', duLieu);
      daSua = false;
      daLuu = true;
      if (gui) await API.post('/api/exams/' + de.id + '/submit?phienBan=' + de.phienBan);
      location.replace('/giaovien/exams.html' + (gui ? '?sent=1' : ''));
    } catch (loi) {
      lay('bao').textContent = (daLuu ? 'Đã lưu nháp. Gửi lại từ Đề thi của tôi. ' : '') + loi.message;
      mau.inert = false;
      if (daLuu) {
        history.replaceState(null, '', '?id=' + de.id);
        lay('gui').disabled = true;
      }
    }
  };
}
