-- Chạy một lần sau 002. Đề soạn trực tuyến giữ ban_pdf bằng 0.
USE quan_ly_de_thi;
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
