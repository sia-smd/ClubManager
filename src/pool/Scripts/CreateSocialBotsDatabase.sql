-- ایجاد دیتابیس SocialBots روی سرور (با کاربر sysadmin / dbcreator اجرا شود)
-- سپس به کاربر اپ (مثلاً karamooz) دسترسی بدهید.

IF DB_ID(N'SocialBots') IS NULL
BEGIN
    CREATE DATABASE SocialBots;
END
GO

USE SocialBots;
GO

-- اگر لاگین اپ جداست، دسترسی بده:
-- CREATE USER [karamooz] FOR LOGIN [karamooz];
-- ALTER ROLE db_owner ADD MEMBER [karamooz];
GO
