USE quanlydethivip;
SET @sql = IF(EXISTS(
 SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE()
 AND table_name = 'cau_hoi' AND column_name = 'huong_dan_cham'
), 'SELECT 1', 'ALTER TABLE cau_hoi ADD COLUMN huong_dan_cham TEXT NULL');
PREPARE cap_nhat FROM @sql;
EXECUTE cap_nhat;
DEALLOCATE PREPARE cap_nhat;
