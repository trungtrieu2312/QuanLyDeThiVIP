-- MySQL 8. Sao lưu trước khi chạy vì cột muc sẽ bị xóa.
-- Giữ nguyên dữ liệu câu hỏi, độ khó, đề thi và mẫu ma trận hiện có.
-- Với ma trận cũ, chọn độ khó từng dòng trong giao diện rồi lưu lại mẫu.
USE quanlydethivip;

SET @lenh = IF(
    EXISTS (SELECT 1 FROM information_schema.columns
            WHERE table_schema = DATABASE() AND table_name = 'ngan_hang_cau_hoi'
              AND column_name = 'muc'),
    'ALTER TABLE ngan_hang_cau_hoi DROP COLUMN muc',
    'SELECT ''OK'' AS trang_thai'
);
PREPARE bo_muc FROM @lenh;
EXECUTE bo_muc;
DEALLOCATE PREPARE bo_muc;

