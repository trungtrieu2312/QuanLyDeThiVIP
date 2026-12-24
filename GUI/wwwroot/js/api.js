// Các trang cũ nạp api.js không có mã phiên bản và gọi Layout.init thay cho BoCuc.khoiTao.
// Đổi URL một lần để lấy lại HTML mới, giữ nguyên mã đề, bộ lọc và vị trí đang xem.
(function kiemTraGiaoDien() {
  const diaChi = new URL(location.href);
  const daThuLai = diaChi.searchParams.has('taiLaiGiaoDien');
  const trangCu = !new URL(document.currentScript.src).searchParams.has('v');

  function taiLai() {
    diaChi.searchParams.set('taiLaiGiaoDien', Date.now());
    location.replace(diaChi.href);
  }

  function baoLoi() {
    const thongBao = document.createElement('section');
    thongBao.className = 'card card-body';
    thongBao.setAttribute('role', 'alert');
    thongBao.innerHTML = `
      <h2>Không tải được giao diện</h2>
      <p>Hãy kiểm tra kết nối và chạy lại ứng dụng từ bản mới nhất của dự án.</p>
      <div><button type="button" class="btn">Tải lại trang</button></div>`;
    thongBao.querySelector('button').onclick = taiLai;
    document.body.replaceChildren(thongBao);
  }

  if (trangCu && !daThuLai) {
    taiLai();
    return;
  }
  let loiKhoiTao = false;
  const ghiLoi = (suKien) => {
    if (suKien.target instanceof HTMLScriptElement || suKien instanceof ErrorEvent) loiKhoiTao = true;
  };
  window.addEventListener('error', ghiLoi, true);
  document.addEventListener('DOMContentLoaded', () => {
    window.removeEventListener('error', ghiLoi, true);
    if (trangCu || (loiKhoiTao && !document.querySelector('.shell'))) {
      if (daThuLai) baoLoi();
      else taiLai();
    } else if (daThuLai) {
      diaChi.searchParams.delete('taiLaiGiaoDien');
      history.replaceState(history.state, '', diaChi.href);
    }
  }, { once: true });
})();

// ================== QUẢN LÝ ĐĂNG NHẬP (lưu trong localStorage) ==================
const XacThuc = {
  layToken() {
    return localStorage.getItem('token');
  },

  layNguoiDung() {
    try {
      return JSON.parse(localStorage.getItem('user'));
    } catch {
      return null;
    }
  },

  // Lưu kết quả của POST /api/auth/login
  luu(dangNhap) {
    localStorage.setItem('token', dangNhap.token);
    localStorage.setItem('expiresAt', dangNhap.expiresAt);
    localStorage.setItem('user', JSON.stringify(dangNhap.user));
  },

  capNhatNguoiDung(phanSua) {
    localStorage.setItem('user', JSON.stringify({ ...this.layNguoiDung(), ...phanSua }));
  },

  xoa() {
    Object.keys(sessionStorage)
      .filter((k) => k.startsWith('exam-draft:'))
      .forEach((k) => sessionStorage.removeItem(k));
    ['token', 'expiresAt', 'user'].forEach((k) => localStorage.removeItem(k));
  },

  daDangNhap() {
    const han = new Date(localStorage.getItem('expiresAt'));
    return !!this.layToken() && han > new Date();
  },

  dangXuat() {
    this.xoa();
    location.href = '/dang-nhap.html';
  },

  // Trang nào cần đăng nhập thì gọi hàm này; chưa đăng nhập sẽ bị đưa về trang login
  yeuCauDangNhap() {
    if (!this.daDangNhap() || !this.layNguoiDung()?.role) {
      this.dangXuat();
      return null;
    }
    return this.layNguoiDung();
  }
};

// ================== GỌI API ==================
class LoiApi extends Error {
  constructor(trangThai, thongBao) {
    super(thongBao);
    this.status = trangThai;
  }
}

// Gom thông báo lỗi từ nhiều dạng server có thể trả về
function layThongBao(duLieu, trangThai) {
  if (duLieu) {
    if (duLieu.message) {
      let loiNhan = duLieu.message;
      // Dạng { message, errors: ["...", "..."] } (ví dụ lỗi khi gửi đề duyệt)
      if (Array.isArray(duLieu.errors) && duLieu.errors.length) loiNhan += '\n• ' + duLieu.errors.join('\n• ');
      return loiNhan;
    }
    // Dạng lỗi kiểm tra dữ liệu của ASP.NET: { errors: { Field: ["..."] } }
    if (duLieu.errors && typeof duLieu.errors === 'object') {
      const tatCa = Object.values(duLieu.errors).flat();
      if (tatCa.length) return tatCa.join('\n');
    }
    if (duLieu.title) return duLieu.title;
  }
  if (trangThai === 403) return 'Bạn không có quyền thực hiện thao tác này';
  if (trangThai === 404) return 'Không tìm thấy dữ liệu';
  if (trangThai >= 500) return 'Lỗi máy chủ, vui lòng thử lại sau';
  return 'Có lỗi xảy ra (mã ' + trangThai + ')';
}

// Hàm gọi API chung: tự gắn token, tự đọc JSON, lỗi thì ném ra LoiApi
async function goiApi(phuongThuc, url, noiDungGui, cauHinhGui = {}) {
  const tieuDeYeuCau = {};
  const token = cauHinhGui.auth === false ? null : XacThuc.layToken();
  if (token) tieuDeYeuCau['Authorization'] = 'Bearer ' + token;
  if (noiDungGui !== undefined && !(noiDungGui instanceof FormData))
    tieuDeYeuCau['Content-Type'] = 'application/json';

  let phanHoi;
  try {
    phanHoi = await fetch(url, {
      method: phuongThuc,
      headers: tieuDeYeuCau,
      body:
        noiDungGui instanceof FormData
          ? noiDungGui
          : noiDungGui !== undefined
            ? JSON.stringify(noiDungGui)
            : undefined
    });
  } catch {
    throw new LoiApi(0, 'Không kết nối được máy chủ, hãy kiểm tra lại');
  }

  let duLieu = null;
  const vanBan = await phanHoi.text();
  if (vanBan) {
    try {
      duLieu = JSON.parse(vanBan);
    } catch {
      duLieu = null;
    }
  }

  // Token hết hạn hoặc bị từ chối: đưa về trang đăng nhập
  if (phanHoi.status === 401 && token) {
    XacThuc.dangXuat();
    throw new LoiApi(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại');
  }

  if (!phanHoi.ok) throw new LoiApi(phanHoi.status, layThongBao(duLieu, phanHoi.status));
  return duLieu;
}

// Cách gọi ngắn gọn: await API.get('/api/exams')
const API = {
  get: (url) => goiApi('GET', url),
  post: (url, noiDungGui) => goiApi('POST', url, noiDungGui),
  put: (url, noiDungGui) => goiApi('PUT', url, noiDungGui),
  delete: (url) => goiApi('DELETE', url)
};

// Tạo query string, bỏ qua giá trị rỗng: taoTruyVan({ keyword: 'abc', status: '' }) => "?keyword=abc"
function taoTruyVan(thamSoTruyVan) {
  const p = new URLSearchParams();
  for (const [k, v] of Object.entries(thamSoTruyVan)) {
    if (v !== undefined && v !== null && v !== '') p.append(k, v);
  }
  const s = p.toString();
  return s ? '?' + s : '';
}

// Tải file (PDF...) có gắn token. Trả về { blob }. Lỗi thì ném LoiApi với thông báo từ server.
async function taiTep(url) {
  const token = XacThuc.layToken();
  let phanHoi;
  try {
    phanHoi = await fetch(url, { headers: token ? { Authorization: 'Bearer ' + token } : {} });
  } catch {
    throw new LoiApi(0, 'Không kết nối được máy chủ, hãy kiểm tra lại');
  }

  if (phanHoi.status === 401 && token) {
    XacThuc.dangXuat();
    throw new LoiApi(401, 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại');
  }

  if (!phanHoi.ok) {
    let duLieu = null;
    try {
      duLieu = JSON.parse(await phanHoi.text());
    } catch {
      duLieu = null;
    }
    throw new LoiApi(phanHoi.status, layThongBao(duLieu, phanHoi.status));
  }

  return { blob: await phanHoi.blob() };
}
