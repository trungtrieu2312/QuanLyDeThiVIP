// Chạy bằng Node.js 22.7 trở lên với lệnh node --test Tests/diem-nhap.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { tinhDiemNhap } from '../GUI/wwwroot/js/modules/de-thi/diem-nhap.js';

const cauHoi = (...diem) => diem.map(score => ({ score }));

test('Cộng điểm cũ và hai tệp, giữ điểm gốc khi chưa chọn thang điểm', () => {
  const cu = cauHoi('0.10', '0.2');
  const word = cauHoi(0.5, 2);
  const excel = cauHoi(2.25, 5.25);
  assert.equal(tinhDiemNhap(cu.concat(word)).tong, 280);
  assert.deepEqual(tinhDiemNhap(cu.concat(word, excel)), { diem: [10, 20, 50, 200, 225, 525], tong: 1030 });
});

test('Cân điểm theo tỷ lệ và không thay đổi dữ liệu khi xem trước', () => {
  const cau = cauHoi('2', 2, 3, 0);
  assert.deepEqual(tinhDiemNhap(cau, '10'), { diem: [286, 286, 428, 0], tong: 1000 });
  assert.deepEqual(cau, cauHoi('2', 2, 3, 0));
  for (let n = 1; n <= 1000; n++) {
    const { diem } = tinhDiemNhap(Array(n).fill({ score: 1 }), 10);
    assert.equal(diem.reduce((a, b) => a + b, 0), 1000);
    assert.ok(Math.max(...diem) - Math.min(...diem) <= 1);
  }
});

test('Chặn điểm sai, thang điểm không khả thi và tổng vượt giới hạn', () => {
  for (const so of ['', 0.123, -1, 101]) assert.throws(() => tinhDiemNhap(cauHoi(so, 1)));
  for (const muc of [0, 0.01, 10.123, 201, 1000]) assert.throws(() => tinhDiemNhap(cauHoi(1, 1), muc));
  const nhieuCau = Array(1000).fill({ score: 1 });
  assert.throws(() => tinhDiemNhap(nhieuCau));
  assert.equal(tinhDiemNhap(nhieuCau, 10).tong, 1000);
});

import { chiaTheoDoKho } from '../GUI/wwwroot/js/modules/de-thi/diem-nhap.js';
const taoCau = (...muc) => muc.map(difficulty => ({ difficulty, score: '1' }));

test('Chia theo độ khó, độc lập với điểm cũ và thứ tự câu', () => {
  const ds = taoCau('Hard', 'Easy', 'Medium');
  assert.deepEqual(chiaTheoDoKho(ds, '10'), [500, 167, 333]);
  assert.deepEqual(chiaTheoDoKho(ds, 12), [600, 200, 400]);
  assert.deepEqual(ds.map(cau => cau.score), ['1','1','1']);
});

test('Cùng độ khó chênh tối đa 0,01 và tổng không bị lệch', () => {
  assert.deepEqual(chiaTheoDoKho(taoCau('Easy','Easy','Easy'), 10), [334,333,333]);
  const ds = taoCau('Easy','Easy','Medium','Medium','Medium','Medium','Hard','Hard');
  assert.deepEqual(chiaTheoDoKho(ds, 10), [63,63,125,125,125,125,187,187]);
});

test('Không chia khi sai độ khó hoặc thang điểm không phù hợp', () => {
  assert.throws(() => chiaTheoDoKho(taoCau(''), 10));
  for (const muc of [0, 0.02, 10.123, 200])
    assert.throws(() => chiaTheoDoKho(taoCau('Easy','Hard'), muc));
});
