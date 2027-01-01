-- Disable foreign key constraints temporarily
EXEC sp_MSforeachtable "ALTER TABLE ? NOCHECK CONSTRAINT ALL"

-- Drop all tables
EXEC sp_MSforeachtable "DROP TABLE ?"


--alter table x drop constraint x