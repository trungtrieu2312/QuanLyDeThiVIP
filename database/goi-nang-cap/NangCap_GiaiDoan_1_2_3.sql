-- Chạy một lần trên cơ sở dữ liệu của sql2.sql. Sao lưu trước khi nâng cấp.
-- Nếu dùng tên khác, thay tên ở dòng USE. Không chạy thêm các tệp 001 đến 004.
USE quan_ly_de_thi;

-- Tự phát hiện cột đã bổ sung ở phiên bản trước.
SET @lenh = IF(EXISTS(
 SELECT 1 FROM information_schema.columns WHERE table_schema=DATABASE()
 AND table_name='de_thi' AND column_name='phien_ban'),
 'SELECT 1 AS da_co_phien_ban',
 'ALTER TABLE de_thi ADD COLUMN phien_ban INT NOT NULL DEFAULT 1');
PREPARE cap_nhat FROM @lenh;
EXECUTE cap_nhat;
DEALLOCATE PREPARE cap_nhat;

-- 002_khoa.sql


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

-- 003_tai_lieu.sql

ALTER TABLE de_thi
 ADD COLUMN ban_pdf INT NOT NULL DEFAULT 0,
 ADD COLUMN ban_duyet INT NULL,
 ADD COLUMN bo_mon_goc INT NULL,
 ADD CONSTRAINT fk_de_bomon_goc FOREIGN KEY (bo_mon_goc) REFERENCES bo_mon(id);
UPDATE de_thi e JOIN mon_hoc m ON m.id=e.subject_id SET e.bo_mon_goc=m.department_id, e.updated_at=e.updated_at WHERE e.id>0;

CREATE TABLE phien_ban_pdf (
 de_id INT NOT NULL,
 so_ban INT NOT NULL,
 thu_muc VARCHAR(250) NOT NULL,
 bam_de CHAR(64) NOT NULL,
 bam_dap_an CHAR(64) NULL,
 tieu_de VARCHAR(200) NOT NULL,
 luc_tao DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
 luc_gui DATETIME NULL,
 PRIMARY KEY(de_id,so_ban),
 CONSTRAINT fk_pdf_de FOREIGN KEY(de_id) REFERENCES de_thi(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 004_nhat_ky_in.sql

ALTER TABLE nhat_ky_in ADD COLUMN ban_pdf INT NULL, ADD COLUMN ly_do VARCHAR(300) NULL,
 ADD CONSTRAINT fk_in_dung_ban FOREIGN KEY(exam_id,ban_pdf) REFERENCES phien_ban_pdf(de_id,so_ban);

SELECT COUNT(*) AS so_bo_mon_da_gan_khoa FROM bo_mon WHERE khoa_id IS NOT NULL;
SELECT COUNT(*) AS so_de_hien_co FROM de_thi;
