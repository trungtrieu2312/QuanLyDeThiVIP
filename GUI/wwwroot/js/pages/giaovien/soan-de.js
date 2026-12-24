import { taoDongBo } from '../../modules/de-thi/tu-dong-luu.js';
import { congCu } from '../../modules/de-thi/cong-cu-de.js?v=13';
import { moSoan } from '../../modules/de-thi/soan-noi-dung.js';
import {
  chupNoiDung,
  luuNhap,
  xoaNhap,
  khoiPhucNhap,
  tongQuan,
  xemTruoc,
} from '../../modules/de-thi/ban-nhap.js';
import {
  TRAC_NGHIEM,
  TU_LUAN,
  quyDoiDiem,
  dinhDang,
  taoCauHoi,
  datLoai,
} from '../../modules/de-thi/cau-hoi.js';
import { taoHtmlCauHoi } from '../../modules/de-thi/hien-thi-cau-hoi.js';
import { thuThap, kiemTraGuiDuyet } from '../../modules/de-thi/kiem-tra-de.js';

const maDeThi = Number(new URLSearchParams(location.search).get('id')) || null;
const toi = BoCuc.khoiTao({
  title: maDeThi ? 'Sửa đề thi' : 'Soạn đề mới',
  roles: ['GiaoVien'],
  active: maDeThi ? '/giaovien/de-thi.html' : null, // sửa đề thì tô sáng mục "Đề thi của tôi"
});
if (toi) batDau();

function batDau() {
  const $ = (id) => document.getElementById(id);

  let danhSachCauHoi = []; // dữ liệu câu hỏi đang soạn
  let maHienTai = maDeThi; // null = chưa lưu lần nào
  let loaiHienTai = 'Mixed';
  let chuaLuu = false; // có thay đổi chưa lưu
  let dangXuLy = false;
  let phienBan = null;
  let noiDungDaLuu;
  let noiDungDangGui = null;
  const lay = () => ({ id: maHienTai, phienBan, questions: danhSachCauHoi, thayDoi: chuaLuu, ban: dangXuLy });
  const dongBo = taoDongBo(toi, lay, luuBanSao);
  async function luuBanSao() {
    const gui = thuThap(danhSachCauHoi);
    if (!gui || dangXuLy) return;
    if (
      !(await GiaoDien.xacNhan({
        title: 'Tạo đề riêng?',
        message: 'Các thay đổi trong tab này sẽ được lưu thành đề mới. Bản trên máy chủ được giữ nguyên.',
        focusCancel: true,
      }))
    )
      return;
    dangXuLy = true;
    $('body').inert = true;
    try {
      const ban = await API.post('/api/exams', { ...gui, title: ('Bản sao · ' + gui.title).slice(0, 200) });
      xoaNhap(toi, maHienTai);
      chuaLuu = false;
      location.assign('/giaovien/soan-de.html?id=' + ban.id);
    } catch (e) {
      GiaoDien.baoLoi(e.message);
    } finally {
      dangXuLy = false;
      $('body').inert = false;
    }
  }
  function themTuKho(ds, cheDo) {
    if (dangXuLy) throw Error('Đang lưu, vui lòng chờ.');
    const rong = !danhSachCauHoi.length;
    const hienCo = cheDo === 'thay' ? [] : danhSachCauHoi;
    const nguon = new Set(hienCo.map((q) => q.nguon).filter(Boolean));
    if (cheDo && ds.some((q) => nguon.has(q.nguon)))
      throw Error('Danh sách đã thay đổi và có câu trùng. Hãy tạo lại ma trận.');
    const sau = hienCo.concat(ds.filter((q) => !q.nguon || !nguon.has(q.nguon)));
    const tong = sau.reduce((sum, q) => sum + Math.round(Number(q.score) * 100), 0);
    if (cheDo && (!Number.isFinite(tong) || tong > 99900 || tong < 1))
      throw Error('Tổng điểm sau khi ghép phải từ 0,01 đến 999.');
    if (cheDo === 'thay') danhSachCauHoi = [];
    for (const q of ds) {
      if (q.nguon && danhSachCauHoi.some((c) => c.nguon === q.nguon)) continue;
      danhSachCauHoi.push({
        ...q,
        id: 0,
        score: String(q.score),
        options: q.options.map((a) => ({ ...a, id: 0 })),
      });
    }
    if (rong || cheDo) $('f-total').value = (tong / 100).toFixed(2);
    if (danhSachCauHoi.some((q) => q.questionType !== loaiHienTai)) $('f-type').value = loaiHienTai = 'Mixed';
    ghiNhanThayDoi();
    hienThi();
    GiaoDien.thanhCong('Đề có ' + danhSachCauHoi.length + ' câu · ' + tong / 100 + ' điểm');
  }

  function hienLanLuu(lucLuu) {
    $('lan-luu').textContent = 'Máy chủ · ' + new Date(lucLuu).toLocaleString('vi-VN');
  }

  function datThongBao(loai, vanBan) {
    const hop = $('notice');
    if (!vanBan) {
      hop.innerHTML = '';
      return;
    }
    const cacBieuTuong = {
      error: 'exclamation-circle-fill',
      warning: 'exclamation-triangle-fill',
      info: 'info-circle-fill',
    };
    hop.innerHTML = `<div class="alert alert-${loai}"><i class="bi bi-${cacBieuTuong[loai]}"></i><div class="msg" id="notice-text"></div></div>`;
    $('notice-text').textContent = vanBan; // textContent: không cần escape
    hop.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  const daThuGon = new WeakSet();
  function thuGon(i, daDong) {
    const the = $('q-' + i),
      nut = the.querySelector('[data-fold]');
    if (daDong) daThuGon.add(danhSachCauHoi[i]);
    else daThuGon.delete(danhSachCauHoi[i]);
    the.querySelector('.q-card-body').hidden = daDong;
    nut.setAttribute('aria-expanded', String(!daDong));
    nut.title = daDong ? 'Mở câu hỏi' : 'Thu gọn câu hỏi';
    nut.firstElementChild.className = daDong ? 'bi bi-chevron-down' : 'bi bi-chevron-up';
  }
  function denCau(i) {
    thuGon(i, false);
    $('q-' + i).scrollIntoView({ block: 'start', behavior: 'smooth' });
    $('q-' + i)
      .querySelector('textarea, [data-soan]')
      .focus({ preventScroll: true });
  }
  $('jump').onclick = (e) => {
    if (e.target.dataset.index) denCau(+e.target.dataset.index);
  };
  let tu = null;
  $('jump').ondragstart = (e) => {
    tu = Number(e.target.dataset.index);
    e.dataTransfer.setData('text/plain', String(tu));
  };
  $('jump').ondragend = () => {
    tu = null;
  };
  $('jump').ondragover = (e) => {
    if (tu !== null) e.preventDefault();
  };
  $('jump').ondrop = (e) => {
    e.preventDefault();
    const den = Number(e.target.dataset.index);
    if (tu === null || !danhSachCauHoi[den] || den === tu) return;
    danhSachCauHoi.splice(den, 0, danhSachCauHoi.splice(tu, 1)[0]);
    tu = null;
    ghiNhanThayDoi();
    hienThi();
    denCau(den);
  };
  $('view-paper').onclick = () => xemTruoc(danhSachCauHoi);
  $('check-paper').onclick = () => {
    datThongBao('', '');
    const noiDungGui = thuThap(danhSachCauHoi);
    if (!noiDungGui) return;
    const cacVanDe = kiemTraGuiDuyet(noiDungGui);
    if (cacVanDe.length) datThongBao('warning', cacVanDe.join('\n'));
    else GiaoDien.thanhCong('Đề đã đủ thông tin để gửi duyệt');
  };
  function hienThi() {
    $('q-list').innerHTML = danhSachCauHoi.length
      ? danhSachCauHoi
          .map((cauHoi, i) => taoHtmlCauHoi(cauHoi, i, loaiHienTai, danhSachCauHoi.length))
          .join('')
      : `<div class="empty"><i class="bi bi-question-circle"></i>Đề chưa có câu hỏi. Bấm nút bên dưới để thêm câu hỏi.</div>`;

    danhSachCauHoi.forEach((cauHoi, i) => {
      if (daThuGon.has(cauHoi)) thuGon(i, true);
    });
    $('add-mc').classList.toggle('hidden', loaiHienTai === TU_LUAN);
    $('add-essay').classList.toggle('hidden', loaiHienTai === TRAC_NGHIEM);
    capNhatTongHop();
    tongQuan(danhSachCauHoi);
  }

  function capNhatTongHop() {
    const n = danhSachCauHoi.length;
    const tongQuyDoi = danhSachCauHoi.reduce((t, cauHoi) => t + quyDoiDiem(cauHoi.score), 0);
    const tongDiemQuyDoi = quyDoiDiem($('f-total').value);
    const tinhTrang = n === 0 ? '' : tongQuyDoi === tongDiemQuyDoi ? 'ok' : 'bad';
    const bieuTuong =
      tinhTrang === 'ok'
        ? 'check-circle-fill'
        : tinhTrang === 'bad'
          ? 'exclamation-circle-fill'
          : 'dash-circle';

    $('sum-text').innerHTML = `
      <span><i class="bi bi-list-ol"></i> ${n} câu</span>
      <span class="sum ${tinhTrang}"><i class="bi bi-${bieuTuong}"></i> Tổng điểm các câu: ${dinhDang(tongQuyDoi)} / ${dinhDang(tongDiemQuyDoi)}</span>`;
    $('distribute').classList.toggle('hidden', n === 0);
  }

  // ---------- Sự kiện trong danh sách câu hỏi ----------
  const danhSach = $('q-list');

  // Gõ chữ: chỉ cập nhật dữ liệu, KHÔNG vẽ lại (vẽ lại sẽ mất con trỏ đang gõ)
  danhSach.addEventListener('input', (e) => {
    const t = e.target;
    const cauHoi = danhSachCauHoi[Number(t.dataset.q)];
    if (!cauHoi) return;

    if (t.dataset.field === 'content') cauHoi.content = t.value;
    else if (t.dataset.field === 'score') {
      cauHoi.score = t.value;
      capNhatTongHop();
    } else if (t.dataset.field === 'optContent') cauHoi.options[Number(t.dataset.o)].content = t.value;
  });

  danhSach.addEventListener('change', (e) => {
    const t = e.target;
    const cauHoi = danhSachCauHoi[Number(t.dataset.q)];
    if (!cauHoi) return;

    if (t.dataset.field === 'difficulty') {
      cauHoi.difficulty = t.value;
    } else if (t.dataset.field === 'questionType') {
      datLoai(cauHoi, t.value);
      hienThi();
    } else if (t.dataset.field === 'correct') {
      const daChon = Number(t.dataset.o);
      cauHoi.options.forEach((dapAn, j) => {
        dapAn.isCorrect = j === daChon;
      });
      t.closest('.q-card')
        .querySelectorAll('.opt-row')
        .forEach((dongDuLieu, j) => dongDuLieu.classList.toggle('correct', j === daChon));
    }
  });

  danhSach.addEventListener('click', async (e) => {
    const nutSoan = e.target.closest('[data-soan]');
    if (nutSoan) {
      const { q, o } = nutSoan.dataset;
      const cau = danhSachCauHoi[+q];
      const muc = o === undefined ? cau : cau.options[+o];
      const ten =
        'Câu ' + (+q + 1) + (o === undefined ? '' : ' · Đáp án ' + String.fromCharCode(65 + Number(o)));
      moSoan(muc, ten, (giaTri) => {
        const cu = muc.content;
        muc.content = giaTri;
        if (new Blob([JSON.stringify(danhSachCauHoi)]).size > 3 * 1024 * 1024) {
          muc.content = cu;
          return false;
        }
        ghiNhanThayDoi();
        hienThi();
        return true;
      });
      return;
    }
    const batTat = e.target.closest('[data-fold]');
    if (batTat) {
      const i = +batTat.dataset.fold;
      thuGon(i, !daThuGon.has(danhSachCauHoi[i]));
      return;
    }
    const nut = e.target.closest('button[data-act]');
    if (!nut || nut.disabled) return;
    const i = Number(nut.dataset.q);
    const cauHoi = danhSachCauHoi[i];
    if (!cauHoi) return;
    switch (nut.dataset.act) {
      case 'up':
        [danhSachCauHoi[i - 1], danhSachCauHoi[i]] = [danhSachCauHoi[i], danhSachCauHoi[i - 1]];
        hienThi();
        break;
      case 'down':
        [danhSachCauHoi[i + 1], danhSachCauHoi[i]] = [danhSachCauHoi[i], danhSachCauHoi[i + 1]];
        hienThi();
        break;
      case 'dup':
        const banSao = structuredClone(cauHoi);
        banSao.id = 0;
        banSao.options.forEach((a) => (a.id = 0));
        danhSachCauHoi.splice(i + 1, 0, banSao);
        hienThi();
        break;
      case 'del': {
        // Câu đã có nội dung thì hỏi lại cho chắc
        if (cauHoi.content.trim() || cauHoi.options.some((dapAn) => dapAn.content.trim())) {
          const thanhCong = await GiaoDien.xacNhan({
            title: 'Xóa câu hỏi',
            message: `Xóa câu ${i + 1}? Việc này không hoàn tác được.`,
            confirmText: 'Xóa',
            danger: true,
          });
          if (!thanhCong) return;
        }
        danhSachCauHoi.splice(i, 1);
        hienThi();
        break;
      }
      case 'addopt':
        if (cauHoi.options.length < 4) {
          cauHoi.options.push({ content: '', isCorrect: false });
          hienThi();
        }
        break;
      case 'delopt':
        if (cauHoi.options.length > 2) {
          cauHoi.options.splice(Number(nut.dataset.o), 1);
          hienThi();
        }
        break;
    }
    ghiNhanThayDoi();
  });

  // ---------- Thêm câu hỏi ----------
  function themCauHoi(loai) {
    danhSachCauHoi.push(taoCauHoi(loai));
    ghiNhanThayDoi();
    hienThi();
    const the = $('q-' + (danhSachCauHoi.length - 1));
    the.scrollIntoView({ behavior: 'smooth', block: 'center' });
    the.querySelector('textarea, [data-soan]').focus({ preventScroll: true });
  }
  $('add-mc').addEventListener('click', () => themCauHoi(TRAC_NGHIEM));
  $('add-essay').addEventListener('click', () => themCauHoi(TU_LUAN));

  // ---------- Đổi loại đề ----------
  $('f-type').addEventListener('change', async () => {
    const loaiMoi = $('f-type').value;
    const loaiCanDung = loaiMoi === TRAC_NGHIEM ? TRAC_NGHIEM : loaiMoi === TU_LUAN ? TU_LUAN : null; // null = Kết hợp, loại nào cũng được
    const saiLoai = loaiCanDung ? danhSachCauHoi.filter((cauHoi) => cauHoi.questionType !== loaiCanDung) : [];

    if (saiLoai.length) {
      const thanhCong = await GiaoDien.xacNhan({
        title: 'Đổi loại đề',
        message: `Có ${saiLoai.length} câu không đúng loại. Nếu đổi, các câu này sẽ được chuyển sang ${loaiCanDung === TRAC_NGHIEM ? 'trắc nghiệm' : 'tự luận'}.`,
        confirmText: 'Đổi loại đề',
      });
      if (!thanhCong) {
        $('f-type').value = loaiHienTai;
        ghiNhanThayDoi();
        return;
      }
      saiLoai.forEach((cauHoi) => datLoai(cauHoi, loaiCanDung));
    }
    loaiHienTai = loaiMoi;
    ghiNhanThayDoi();
    hienThi();
  });

  $('f-total').addEventListener('input', capNhatTongHop);

  // ---------- Chia đều điểm ----------
  $('distribute').addEventListener('click', () => {
    const tongDiemQuyDoi = quyDoiDiem($('f-total').value);
    const n = danhSachCauHoi.length;
    if (!n || tongDiemQuyDoi <= 0) return GiaoDien.baoLoi('Hãy nhập tổng điểm của đề trước');

    const coSo = Math.floor(tongDiemQuyDoi / n);
    const phanDu = tongDiemQuyDoi - coSo * n; // phần dư dồn vào câu cuối để tổng luôn khớp
    danhSachCauHoi.forEach((cauHoi, i) => {
      cauHoi.score = String((coSo + (i === n - 1 ? phanDu : 0)) / 100);
    });
    ghiNhanThayDoi();
    hienThi();
    GiaoDien.thanhCong('Đã chia đều điểm cho các câu');
  });

  // ---------- Lưu ----------
  // Lần đầu tạo đề bằng POST. Những lần sau dùng PUT kèm phiên bản đã mở.
  async function luu(noiDungGui) {
    const banGui = chupNoiDung(danhSachCauHoi),
      maCu = maHienTai;
    noiDungDangGui = banGui;
    luuNhapNgay();
    let ketQua;
    if (maHienTai) {
      ketQua = await API.put(`/api/exams/${maHienTai}`, { ...noiDungGui, phienBan });
    } else {
      ketQua = await API.post('/api/exams', noiDungGui);
      maHienTai = ketQua.id;
      history.replaceState(null, '', `?id=${maHienTai}`); // từ giờ coi như đang sửa đề này
      $('page-title').textContent = 'Sửa đề ' + ketQua.code;
    }
    // Chỉ đánh dấu đã lưu phần nội dung thực sự gửi đi.
    noiDungDaLuu = banGui;
    if (chupNoiDung(danhSachCauHoi) === banGui) {
      ketQua.questions.forEach((q, i) => {
        danhSachCauHoi[i].id = q.id;
        q.options.forEach((a, j) => (danhSachCauHoi[i].options[j].id = a.id));
      });
      noiDungDaLuu = chupNoiDung(danhSachCauHoi);
    }
    phienBan = ketQua.phienBan;
    hienLanLuu(ketQua.updatedAt || Date.now());
    chuaLuu = chupNoiDung(danhSachCauHoi) !== noiDungDaLuu;
    clearTimeout(henGio);
    if (maCu !== maHienTai || !chuaLuu) xoaNhap(toi, maCu);
    if (chuaLuu) luuNhapNgay();
    else $('saved').textContent = 'Đã lưu mọi thay đổi';
    if ($('cac-ma')) $('phan').replaceChildren();
    await dongBo.daLuu(maCu);
    return ketQua;
  }

  $('btn-save').addEventListener('click', async () => {
    if (dangXuLy) return;
    datThongBao('', '');
    const noiDungGui = thuThap(danhSachCauHoi);
    if (!noiDungGui) return;

    dangXuLy = true;
    GiaoDien.datTrangThaiTai($('btn-save'), true, 'Đang lưu...');
    try {
      await luu(noiDungGui);
      GiaoDien.thanhCong(
        chuaLuu ? 'Đã lưu phiên bản trước. Bạn còn thay đổi mới chưa lưu.' : 'Đã lưu đề thi',
      );
    } catch (loiGapPhai) {
      if (!chuaLuu) {
        noiDungDangGui = null;
        ghiNhanThayDoi();
      }
      if (loiGapPhai.status === 409) {
        datThongBao('error', loiGapPhai.message);
        dongBo.xungDot();
      }
      GiaoDien.baoLoi(loiGapPhai.message);
    } finally {
      noiDungDangGui = null;
      GiaoDien.datTrangThaiTai($('btn-save'), false);
      dangXuLy = false;
    }
  });

  $('btn-submit').addEventListener('click', async () => {
    if (dangXuLy) return;
    datThongBao('', '');
    const noiDungGui = thuThap(danhSachCauHoi);
    if (!noiDungGui) return;

    const vanDe = kiemTraGuiDuyet(noiDungGui);
    if (vanDe.length) {
      datThongBao('error', 'Đề chưa đủ điều kiện gửi duyệt:\n• ' + vanDe.join('\n• '));
      return;
    }

    const phienBanDaKiemTra = lanThayDoi;
    if (chuaLuu && maHienTai) {
      try {
        const cacMa = await API.get('/api/ma-de/' + maHienTai);
        if (cacMa.length)
          return GiaoDien.baoLoi('Bạn đã sửa đề sau khi trộn. Hãy bấm Lưu rồi tạo lại bộ mã trước khi gửi.');
      } catch (e) {
        return GiaoDien.baoLoi(e.message);
      }
    }
    const thanhCong = await GiaoDien.xacNhan({
      title: 'Gửi duyệt',
      message: 'Lưu đề và gửi cho Trưởng bộ môn duyệt? Trong lúc chờ duyệt bạn không sửa được đề.',
      confirmText: 'Gửi duyệt',
    });
    if (!thanhCong) return;
    if (lanThayDoi !== phienBanDaKiemTra || dangXuLy)
      return GiaoDien.baoLoi('Đề vừa thay đổi. Hãy kiểm tra và gửi lại.');
    $('body').inert = true;
    dangXuLy = true;
    GiaoDien.datTrangThaiTai($('btn-submit'), true, 'Đang gửi...');
    try {
      await luu(noiDungGui);
      noiDungDangGui = null;
      if (chuaLuu) throw new Error('Đề vừa thay đổi. Hãy kiểm tra lại trước khi gửi.');
      await API.post(`/api/exams/${maHienTai}/submit?phienBan=${phienBan}`);
      chuaLuu = false;
      location.href = '/giaovien/de-thi.html?sent=1';
    } catch (loiGapPhai) {
      // Nếu đã lưu được nhưng gửi lỗi, nội dung vẫn an toàn ở dạng nháp
      noiDungDangGui = null;
      $('body').inert = false;
      datThongBao('error', loiGapPhai.message);
      GiaoDien.datTrangThaiTai($('btn-submit'), false);
      dangXuLy = false;
    }
  });

  // ---------- Cảnh báo khi rời trang mà chưa lưu ----------
  let lanThayDoi = 0,
    henGio;
  function luuNhapNgay() {
    // Có thể người dùng đã hoàn tác trong lúc máy chủ đang lưu bản khác.
    const khacBanGui = noiDungDangGui !== null && chupNoiDung(danhSachCauHoi) !== noiDungDangGui;
    if ((chuaLuu || khacBanGui) && XacThuc.layNguoiDung()?.id === toi.id)
      luuNhap(toi, maHienTai, danhSachCauHoi, phienBan);
  }
  function ghiNhanThayDoi() {
    lanThayDoi++;
    dongBo.hen();
    chuaLuu = chupNoiDung(danhSachCauHoi) !== noiDungDaLuu;
    clearTimeout(henGio);
    if (!chuaLuu && noiDungDangGui === null) {
      xoaNhap(toi, maHienTai);
      $('saved').textContent = 'Không có thay đổi chưa lưu';
      return;
    }
    $('saved').textContent = 'Chưa lưu lên máy chủ';
    henGio = setTimeout(luuNhapNgay, 600);
  }
  for (const suKien of ['input', 'change'])
    $('body').addEventListener(suKien, () => {
      ghiNhanThayDoi();
      tongQuan(danhSachCauHoi);
    });
  window.addEventListener('pagehide', luuNhapNgay);
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) luuNhapNgay();
  });
  BoCuc.canhBaoRoiTrang(() => chuaLuu || noiDungDangGui !== null, luuNhapNgay);

  async function khoiTao() {
    try {
      // Lấy lại thông tin mới nhất (Admin có thể vừa đổi bộ môn của bạn)
      const hoSo = await API.get('/api/auth/me');
      if (!hoSo.departmentId) {
        $('loading').innerHTML =
          `<div class="alert alert-error"><i class="bi bi-exclamation-circle-fill"></i><div>Tài khoản của bạn chưa thuộc bộ môn nào nên chưa soạn được đề. Hãy liên hệ quản trị viên.</div></div>`;
        return;
      }

      const [cacMonHoc, cacDotThi, deThi] = await Promise.all([
        API.get('/api/subjects' + taoTruyVan({ departmentId: hoSo.departmentId, onlyActive: true })),
        API.get('/api/exam-periods'),
        maDeThi ? API.get('/api/exams/' + maDeThi) : Promise.resolve(null),
      ]);

      if (deThi?.banPdf) {
        location.replace('/giaovien/tai-pdf.html?id=' + deThi.id);
        return;
      }
      if (deThi && deThi.status !== 'Draft' && deThi.status !== 'NeedsRevision') {
        const ten = (GiaoDien.STATUS[deThi.status] || { text: deThi.status }).text;
        GiaoDien.baoLoi(`Đề đang ở trạng thái "${ten}" nên không thể sửa`);
        setTimeout(() => {
          location.href = '/giaovien/de-thi.html';
        }, 1500);
        return;
      }

      $('f-subject').innerHTML =
        '<option value="">-- Chọn môn học --</option>' +
        cacMonHoc
          .map(
            (s) =>
              `<option value="${s.id}">${GiaoDien.maHoaHtml(s.code)} - ${GiaoDien.maHoaHtml(s.name)}</option>`,
          )
          .join('');

      // Đợt thi: chỉ hiện đợt đang mở (riêng đợt đã đóng mà đề đang dùng thì vẫn giữ)
      const dotHienTai = deThi ? deThi.examPeriodId : null;
      $('f-period').innerHTML =
        '<option value="">-- Chưa chọn --</option>' +
        cacDotThi
          .filter((p) => !p.isClosed || p.id === dotHienTai)
          .map(
            (p) =>
              `<option value="${p.id}">${GiaoDien.maHoaHtml(p.name)}${p.isClosed ? ' (đã đóng)' : ''}</option>`,
          )
          .join('');

      if (deThi) {
        $('page-title').textContent = 'Sửa đề ' + deThi.code;
        $('page-sub').innerHTML = GiaoDien.nhanTrangThai(deThi.status);
        $('f-title').value = deThi.title;
        $('f-subject').value = String(deThi.subjectId);
        $('f-period').value = deThi.examPeriodId ? String(deThi.examPeriodId) : '';
        $('f-type').value = deThi.examType;
        $('f-duration').value = deThi.durationMinutes;
        $('f-total').value = deThi.totalScore;
        $('f-notes').value = deThi.notes || '';
        loaiHienTai = deThi.examType;

        danhSachCauHoi = deThi.questions.map((cauHoi) => ({
          id: cauHoi.id,
          nguon: cauHoi.nguon,
          khoaTron: cauHoi.khoaTron,
          doanChung: cauHoi.doanChung,
          content: cauHoi.content,
          questionType: cauHoi.questionType,
          difficulty: cauHoi.difficulty,
          score: String(cauHoi.score),
          options: cauHoi.options.map((dapAn) => ({
            id: dapAn.id,
            content: dapAn.content,
            isCorrect: dapAn.isCorrect,
          })),
        }));

        if ($('f-subject').value === '') {
          datThongBao(
            'warning',
            'Môn học trước đây của đề này đã bị ẩn. Hãy chọn môn học khác trước khi lưu.',
          );
        }

        if (deThi.status === 'NeedsRevision') {
          $('submit-text').textContent = 'Lưu và gửi lại duyệt';
          const lichSu = await API.get(`/api/exams/${maDeThi}/history`);
          const biTuChoi = [...lichSu].reverse().find((h) => h.action === 'Reject');
          if (biTuChoi) {
            $('revision-box').innerHTML = `
              <div class="alert alert-warning">
                <i class="bi bi-chat-left-text-fill"></i>
                <div>
                  <b>Trưởng bộ môn yêu cầu chỉnh sửa</b> (${GiaoDien.maHoaHtml(biTuChoi.performerName)}, ${GiaoDien.dinhDangNgayGio(biTuChoi.createdAt)})
                  <div class="msg mt-8">${GiaoDien.maHoaHtml(biTuChoi.comment || '(không có nhận xét)')}</div>
                </div>
              </div>`;
          }
        }
      }

      phienBan = deThi?.phienBan ?? null;
      if (deThi?.updatedAt) hienLanLuu(deThi.updatedAt);
      noiDungDaLuu = chupNoiDung(danhSachCauHoi);
      await dongBo.doc(maDeThi);
      const banNhap = await khoiPhucNhap(toi, maDeThi);
      if (banNhap) {
        danhSachCauHoi = banNhap.questions;
        loaiHienTai = $('f-type').value;
        ghiNhanThayDoi();
        if (chuaLuu && maDeThi && banNhap.phienBan !== phienBan) {
          // Không gắn phiên bản mới cho nội dung khôi phục từ đề cũ.
          phienBan = banNhap.phienBan ?? null;
          datThongBao(
            'error',
            'Nháp này dựa trên phiên bản cũ. Sao chép phần cần giữ, tải lại và chọn “Bỏ bản nháp” để mở đề mới nhất.',
          );
        }
      }
      if (!banNhap && dongBo.daDoc()) await dongBo.daLuu(maDeThi);
      if (!deThi)
        $('page-sub').textContent = 'Tự lưu nháp trong tab và đồng bộ lên máy chủ. Bấm Lưu để tạo phiên bản.';
      // Giữ đoạn dẫn của bản cũ khi chuyển sang từng câu độc lập, kể cả nháp trong tab.
      for (const q of danhSachCauHoi) {
        if (q.doanChung) {
          const { chu, anh } = NoiDung.doc(q.content);
          const text = q.doanChung + '\n\n' + chu;
          q.content = NoiDung.laNangCao(q.content) ? NoiDung.goi(text, anh) : text;
          delete q.doanChung;
        }
      }
      congCu(toi, lay, themTuKho, dongBo);
      dongBo.kiemTra();
      if (new URLSearchParams(location.search).has('chon')) {
        const key = 'exam-draft:' + toi.id + ':pick';
        const pick = JSON.parse(sessionStorage.getItem(key));
        if (pick && (!banNhap || !$('f-subject').value || +$('f-subject').value === pick.mon)) {
          $('f-subject').value = pick.mon;
          themTuKho(pick.cau);
          sessionStorage.removeItem(key);
          history.replaceState(null, '', location.pathname);
        } else if (pick) GiaoDien.baoLoi('Nháp đang ở môn khác. Hãy lưu nháp trước.');
      }
      $('loading').classList.add('hidden');
      $('body').classList.remove('hidden');
      hienThi();
    } catch (loiGapPhai) {
      $('loading').innerHTML =
        `<div class="alert alert-error"><i class="bi bi-exclamation-circle-fill"></i><div>${GiaoDien.maHoaHtml(loiGapPhai.message)}</div></div>`;
      if (maDeThi)
        setTimeout(() => {
          location.href = '/giaovien/de-thi.html';
        }, 2500);
    }
  }

  khoiTao();
}
