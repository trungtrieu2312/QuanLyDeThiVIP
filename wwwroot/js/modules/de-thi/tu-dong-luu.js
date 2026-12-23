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
  let docDuoc = false;
  function xungDot() {
    voHieu = true;
    if ($('sao-de')) return;
    $('tien-ich').insertAdjacentHTML(
      'afterbegin',
      '<div class="hop">Bản trên máy chủ đã thay đổi. Nháp tab này chưa đồng bộ. <button type="button" id="sao-de" class="btn">Lưu thành bản sao</button></div>',
    );
    $('sao-de').onclick = sao;
  }
  function gui() {
    huy();
    hang = hang
      .then(async () => {
        if (voHieu || lan === null || XacThuc.layNguoiDung()?.id !== toi.id) return;
        const { id, phienBan, thayDoi, questions } = lay();
        if (!thayDoi && !coNhap) return;
        const data = Object.fromEntries(
          ['title', 'subject', 'period', 'duration', 'total', 'notes', 'type'].map((k) => [
            k,
            $('f-' + k).value,
          ]),
        );
        const res = await API.put(url(id), {
          lan,
          phienBan,
          data: thayDoi ? { data, questions, phienBan, time: Date.now() } : null,
        });
        lan = res.lan;
        coNhap = thayDoi;
        if (thayDoi) $('lan-luu').textContent = 'Nháp máy chủ · ' + new Date().toLocaleTimeString('vi-VN');
      })
      .catch((e) => {
        if (e.status === 409) xungDot();
        $('lan-luu').textContent = 'Chưa đồng bộ · ' + e.message;
      });
  }
  return {
    xungDot,
    daDoc: () => docDuoc,
    async doc(id) {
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
        if (!local || remote.time > local.time) {
          if (
            local &&
            !(await GiaoDien.xacNhan({
              title: 'Có hai bản nháp',
              message: 'Dùng nháp máy chủ mới hơn thay cho nháp trong tab?',
              confirmText: 'Dùng máy chủ',
              cancelText: 'Giữ trong tab',
            }))
          )
            return;
          sessionStorage.setItem(khoa(id), r.du_lieu);
        }
        docDuoc = true;
      } catch (e) {
        voHieu = true;
        $('lan-luu').textContent = 'Không đọc được nháp máy chủ · ' + e.message;
      }
    },
    hen() {
      clearTimeout(tre);
      tre = setTimeout(gui, 5000);
      gioiHan ??= setTimeout(gui, 30000);
    },
    async daLuu(id) {
      huy();
      await hang;
      try {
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
        voHieu = true;
        $('lan-luu').textContent = 'Đã lưu đề. Chưa dọn nháp máy chủ.';
      }
      if (lay().thayDoi) this.hen();
    },
  };
}
