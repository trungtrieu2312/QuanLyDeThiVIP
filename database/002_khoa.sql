-- Chạy một lần sau 001. Đổi tên cơ sở dữ liệu nếu bạn dùng tên khác.
USE quan_ly_de_thi;

CREATE TABLE khoa (
 id INT AUTO_INCREMENT PRIMARY KEY,
 code VARCHAR(20) NOT NULL UNIQUE,
 name VARCHAR(150) NOT NULL,
 is_active BOOLEAN NOT NULL DEFAULT TRUE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO khoa (code, name) VALUES ('CHUA_PHAN', 'Chưa phân khoa');
ALTER TABLE bo_mon ADD COLUMN khoa_id INT NULL,
 ADD CONSTRAINT fk_bo_mon_khoa FOREIGN KEY (khoa_id) REFERENCES khoa(id);
UPDATE bo_mon SET khoa_id=(SELECT id FROM khoa WHERE code='CHUA_PHAN') WHERE id>0 AND khoa_id IS NULL;
ALTER TABLE bo_mon MODIFY khoa_id INT NOT NULL;
