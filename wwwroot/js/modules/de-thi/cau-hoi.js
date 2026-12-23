const TRAC_NGHIEM = 'MultipleChoice';
const TU_LUAN = 'Essay';
const quyDoiDiem = (v) => {
  const x = Number(v);
  return Number.isFinite(x) ? Math.round(x * 100) : 0;
};
const dinhDang = (phanTramDiem) => (phanTramDiem / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 });
const toiDaHaiSoLe = (x) => Math.abs(x * 100 - Math.round(x * 100)) < 1e-6;

const dapAnTrong = () => [0, 1, 2, 3].map(() => ({ content: '', isCorrect: false }));
const taoCauHoi = (loai) => ({
  content: '',
  questionType: loai,
  difficulty: 'Medium',
  score: '1',
  options: loai === TRAC_NGHIEM ? dapAnTrong() : [],
});

// Đổi loại câu: giữ lại đáp án cũ để nếu đổi ngược lại thì không mất
function datLoai(cauHoi, loai) {
  if (cauHoi.questionType === loai) return;
  if (loai === TU_LUAN) {
    cauHoi._opts = cauHoi.options;
    cauHoi.options = [];
  } else cauHoi.options = cauHoi._opts && cauHoi._opts.length ? cauHoi._opts : dapAnTrong();
  cauHoi.questionType = loai;
}

export { TRAC_NGHIEM, TU_LUAN, quyDoiDiem, dinhDang, toiDaHaiSoLe, taoCauHoi, datLoai };
