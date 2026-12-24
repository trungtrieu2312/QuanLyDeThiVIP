import { quyDoiDiem, toiDaHaiSoLe } from './cau-hoi.js';

// Tính trước trên số nguyên (đơn vị 0,01 điểm), chưa thay đổi câu trong đề.
export function tinhDiemNhap(cacCau, thangDiem = null) {
  const diem = cacCau.map(({ score }, i) => {
    const so = Number(score);
    if (score === '' || !(so >= 0 && so <= 100) || !toiDaHaiSoLe(so))
      throw Error('Kiểm tra điểm câu ' + (i + 1) + ' trong đề.');
    return quyDoiDiem(so);
  });
  const tongGoc = diem.reduce((tong, so) => tong + so, 0);
  if (!tongGoc) throw Error('Cần ít nhất một câu có điểm lớn hơn 0.');
  if (thangDiem === null) {
    if (tongGoc > 99900) throw Error('Tổng vượt 999 điểm. Hãy chọn cân theo thang điểm hoặc bớt câu.');
    return { diem, tong: tongGoc };
  }

  const muc = Number(thangDiem);
  if (!(muc >= 0.01 && muc <= 999) || !toiDaHaiSoLe(muc))
    throw Error('Thang điểm từ 0,01 đến 999, tối đa hai chữ số thập phân.');
  const tong = quyDoiDiem(muc);
  const ketQua = diem.map(so => Math.floor(so * tong / tongGoc));
  // Chia phần lẻ cho các câu có số dư lớn nhất để tổng khớp chính xác.
  const thieu = tong - ketQua.reduce((t, so) => t + so, 0);
  const thuTu = diem.map((so, i) => ({ i, du: so * tong % tongGoc })).sort((a, b) => b.du - a.du);
  for (let i = 0; i < thieu; i++) ketQua[thuTu[i].i]++;
  if (ketQua.some(so => so > 10000)) throw Error('Có câu vượt 100 điểm. Hãy giảm thang điểm.');
  if (ketQua.some((so, i) => !so && diem[i])) throw Error('Có câu bị làm tròn về 0. Hãy tăng thang điểm.');
  return { diem: ketQua, tong };
}
