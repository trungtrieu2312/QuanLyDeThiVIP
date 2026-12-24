import { $ } from '../../pages/cong-cu.js';

// Xếp hàng các lần ghi. Chỉ xóa đúng bản nháp mà tab này đã đọc.
export function taoDongBo(toi, lay, sao) {
  let lan = null,
    coNhap = false,
    hang = Promise.resolve(),
    tre,
    gioiHan,
    voHieu = false;
  const url = (id) => '/api/soan/' + (id || 0) + '/nhap';
  const khoa = (id) => 'exam-draft:' + toi.id + ':' + (id || 'new');
  const huy = () => {
    clearTimeout(tre);
    clearTimeout(gioiHan);
    gioiHan = null;
  };
  let docDuoc = false,
    thuLai,
    cho = 2000,
    canGui = false,
    chuaChac = null,
    dangDoc = false;
  const thongBao = (s) => ($('lan-luu').textContent = s);
  function henLai() {
    clearTimeout(thuLai);
    if (!voHieu && navigator.onLine) {
      thuLai = setTimeout(gui, cho);
      cho = Math.min(60000, cho * 2);
    }
  }
  function loi(e) {
    if (e.status === 409) {
      xungDot();
      thongBao('Có xung đột · Chưa đồng bộ');
      return;
    }
    if (!e.status || e.status >= 500 || e.status === 429) {
      thongBao('Chưa đồng bộ · Sẽ thử lại khi có kết nối');
      henLai();
    } else thongBao('Chưa đồng bộ · ' + e.message);
  }
  window.addEventListener('offline', () => thongBao('Mất kết nối · Kiểm tra trạng thái nháp trong tab'));
  window.addEventListener('online', () => {
    if (voHieu || dangDoc) return;
    if (canGui || lan === null || chuaChac) gui();
    else thongBao('Đã kết nối lại');
  });
  async function kiemTraLai(id) {
    const r = await API.get(url(id));
    if (lan === null) {
      if (r.du_lieu) throw Object.assign(Error('Có bản nháp trên máy chủ.'), { status: 409 });
    } else if (r.lan !== lan) {
      // Có thể máy chủ đã lưu nhưng phản hồi không về được tab.
      if (!chuaChac || r.lan !== lan + 1 || (r.du_lieu ?? null) !== chuaChac.noiDung)
        throw Object.assign(Error('Nháp đã thay đổi.'), { status: 409 });
    }
    lan = r.lan;
    coNhap = !!r.du_lieu;
    chuaChac = null;
  }
  function xungDot() {
    voHieu = true;
    clearTimeout(thuLai);
    if ($('sao-de') || !$('tien-ich')) return;
    $('tien-ich').insertAdjacentHTML(
      'afterbegin',
      '<div class="hop">Bản trên máy chủ đã thay đổi. Nháp tab này chưa đồng bộ. <button type="button" id="sao-de" class="btn">Lưu thành bản sao</button></div>',
    );
    $('sao-de').onclick = sao;
  }
  function gui() {
    huy();
    clearTimeout(thuLai);
    hang = hang
      .then(async () => {
        if (voHieu || XacThuc.layNguoiDung()?.id !== toi.id) return;
        if (!navigator.onLine) {
          thongBao('Mất kết nối · Chưa đồng bộ');
          return;
        }
        if (lay().ban) {
          henLai();
          return;
        }
        const id = lay().id;
        if (lan === null || chuaChac) await kiemTraLai(id);
        if (lay().id !== id || lay().ban) {
          henLai();
          return;
        }
        if (!canGui) {
          thongBao('Đã kết nối lại');
          return;
        }
        const { phienBan, thayDoi, questions } = lay();
        if (!thayDoi && !coNhap) {
          canGui = false;
          return;
        }
        const data = Object.fromEntries(
          ['title', 'subject', 'period', 'duration', 'total', 'notes', 'type'].map((k) => [
            k,
            $('f-' + k).value,
          ]),
        );
        const payload = thayDoi ? { data, questions, phienBan, time: Date.now() } : null;
        chuaChac = { noiDung: payload ? JSON.stringify(payload) : null };
        canGui = false;
        const res = await API.put(url(id), { lan, phienBan, data: payload });
        chuaChac = null;
        cho = 2000;
        lan = res.lan;
        coNhap = thayDoi;
        if (thayDoi && !canGui)
          $('lan-luu').textContent = 'Nháp máy chủ · ' + new Date().toLocaleTimeString('vi-VN');
      })
      .catch((e) => {
        canGui = true;
        loi(e);
      });
  }
  return {
    xungDot,
    daDoc: () => docDuoc,
    kiemTra: () => {
      if (voHieu) xungDot();
    },
    async doc(id) {
      dangDoc = true;
      try {
        const r = await API.get(url(id));
        lan = r.lan;
        coNhap = !!r.du_lieu;
        if (!coNhap) {
          docDuoc = true;
          return;
        }
        const remote = JSON.parse(r.du_lieu),
          local = JSON.parse(sessionStorage.getItem(khoa(id)));
        const khac =
          local &&
          JSON.stringify([local.data, local.questions, local.phienBan]) !==
            JSON.stringify([remote.data, remote.questions, remote.phienBan]);
        if (!local || khac) {
          if (
            local &&
            !(await GiaoDien.xacNhan({
              title: 'Có hai bản nháp',
              message:
                'Nháp trong tab và máy chủ khác nhau. Dùng bản máy chủ? Giữ bản trong tab sẽ tạm dừng đồng bộ để bạn có thể lưu bản sao.',
              confirmText: 'Dùng máy chủ',
              cancelText: 'Giữ trong tab',
            }))
          ) {
            voHieu = true;
            return;
          }
          sessionStorage.setItem(khoa(id), r.du_lieu);
        }
        docDuoc = true;
      } catch (e) {
        lan = null;
        loi(e);
      } finally {
        dangDoc = false;
      }
    },
    hen() {
      canGui = true;
      clearTimeout(tre);
      tre = setTimeout(gui, 5000);
      gioiHan ??= setTimeout(gui, 30000);
    },
    async daLuu(id) {
      huy();
      await hang;
      clearTimeout(thuLai);
      canGui = false;
      try {
        if (chuaChac && !voHieu) await kiemTraLai(id);
        if (coNhap && !voHieu) {
          const r = await API.put(url(id), { lan, data: null });
          lan = r.lan;
          coNhap = false;
        }
        if (id !== lay().id) {
          lan = 0;
          voHieu = false;
          coNhap = false;
        }
      } catch (e) {
        if (id === lay().id) {
          canGui = true;
          loi(e);
        } else {
          lan = 0;
          chuaChac = null;
          coNhap = false;
          voHieu = false;
        }
        thongBao('Đã lưu đề. Chưa dọn nháp máy chủ.');
      }
      if (lay().thayDoi) this.hen();
    },
  };
}
