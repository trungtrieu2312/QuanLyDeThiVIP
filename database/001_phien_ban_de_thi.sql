-- Chạy một lần trên cơ sở dữ liệu hiện tại trước khi khởi động phiên bản API mới.
ALTER TABLE de_thi ADD COLUMN phien_ban INT NOT NULL DEFAULT 1;
