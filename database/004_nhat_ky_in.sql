-- Chạy một lần sau 003. Lượt in cũ giữ nguyên, không tự gán phiên bản.
USE quan_ly_de_thi;
ALTER TABLE nhat_ky_in ADD COLUMN ban_pdf INT NULL, ADD COLUMN ly_do VARCHAR(300) NULL,
 ADD CONSTRAINT fk_in_dung_ban FOREIGN KEY(exam_id,ban_pdf) REFERENCES phien_ban_pdf(de_id,so_ban);
