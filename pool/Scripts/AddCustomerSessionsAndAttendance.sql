-- اجرا روی دیتابیس PoolManager

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'CustomerUserId')
    ALTER TABLE dbo.Credit ADD CustomerUserId INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'UserCompanyServiceId')
    ALTER TABLE dbo.Credit ADD UserCompanyServiceId INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Credit_CustomerUser')
    ALTER TABLE dbo.Credit ADD CONSTRAINT FK_Credit_CustomerUser
        FOREIGN KEY (CustomerUserId) REFERENCES dbo.Users(Id);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Credit_UserCompanyService')
    ALTER TABLE dbo.Credit ADD CONSTRAINT FK_Credit_UserCompanyService
        FOREIGN KEY (UserCompanyServiceId) REFERENCES dbo.UserCompanyServices(Id);

IF OBJECT_ID(N'dbo.UserSession', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserSession (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserCompanyServiceId INT NOT NULL,
        SessionNumber INT NOT NULL,
        ScheduledDate DATE NULL,
        IsAttended BIT NOT NULL CONSTRAINT DF_UserSession_IsAttended DEFAULT (0),
        AttendedAt SMALLDATETIME NULL,
        MarkedByUserId INT NULL,
        CONSTRAINT FK_UserSession_UserCompanyServices FOREIGN KEY (UserCompanyServiceId)
            REFERENCES dbo.UserCompanyServices(Id),
        CONSTRAINT FK_UserSession_MarkedBy FOREIGN KEY (MarkedByUserId)
            REFERENCES dbo.Users(Id)
    );
    CREATE INDEX IX_UserSession_Enrollment ON dbo.UserSession(UserCompanyServiceId);
END

IF OBJECT_ID(N'dbo.ClassSchedule', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClassSchedule (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CompanyServiceId INT NOT NULL,
        DayOfWeek INT NOT NULL,
        StartTime TIME NOT NULL,
        EndTime TIME NOT NULL,
        CONSTRAINT FK_ClassSchedule_CompanyServices FOREIGN KEY (CompanyServiceId)
            REFERENCES dbo.CompanyServices(Id)
    );
    CREATE UNIQUE INDEX UX_ClassSchedule_CompanyServiceId ON dbo.ClassSchedule(CompanyServiceId);
END

IF OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClassScheduleDay (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ClassScheduleId INT NOT NULL,
        DayOfWeek INT NOT NULL,
        CONSTRAINT FK_ClassScheduleDay_ClassSchedule FOREIGN KEY (ClassScheduleId)
            REFERENCES dbo.ClassSchedule(Id),
        CONSTRAINT UX_ClassScheduleDay UNIQUE (ClassScheduleId, DayOfWeek)
    );
END

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
   AND OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.ClassScheduleDay (ClassScheduleId, DayOfWeek)
    SELECT cs.Id, cs.DayOfWeek FROM dbo.ClassSchedule cs
    WHERE cs.DayOfWeek IS NOT NULL
      AND NOT EXISTS (
        SELECT 1 FROM dbo.ClassScheduleDay d
        WHERE d.ClassScheduleId = cs.Id AND d.DayOfWeek = cs.DayOfWeek
    );
END

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
    ALTER TABLE dbo.ClassSchedule ALTER COLUMN DayOfWeek INT NULL;

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
   AND OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NOT NULL
    ALTER TABLE dbo.ClassSchedule DROP COLUMN DayOfWeek;

IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClassTeacher (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ClassScheduleId INT NOT NULL,
        UserId INT NOT NULL,
        StartDate DATE NOT NULL CONSTRAINT DF_ClassTeacher_StartDate DEFAULT (CAST(GETDATE() AS DATE)),
        EndDate DATE NULL,
        AddedAt SMALLDATETIME NOT NULL CONSTRAINT DF_ClassTeacher_AddedAt DEFAULT (GETDATE()),
        RemovedAt SMALLDATETIME NULL,
        AddedByUserId INT NULL,
        RemovedByUserId INT NULL,
        CONSTRAINT FK_ClassTeacher_ClassSchedule FOREIGN KEY (ClassScheduleId)
            REFERENCES dbo.ClassSchedule(Id),
        CONSTRAINT FK_ClassTeacher_Users FOREIGN KEY (UserId)
            REFERENCES dbo.Users(Id)
    );
    CREATE INDEX IX_ClassTeacher_Schedule ON dbo.ClassTeacher(ClassScheduleId);
END

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'StartDate')
    ALTER TABLE dbo.ClassTeacher ADD StartDate DATE NOT NULL CONSTRAINT DF_ClassTeacher_StartDate2 DEFAULT (CAST(GETDATE() AS DATE));

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'EndDate')
    ALTER TABLE dbo.ClassTeacher ADD EndDate DATE NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedAt')
    ALTER TABLE dbo.ClassTeacher ADD AddedAt SMALLDATETIME NOT NULL CONSTRAINT DF_ClassTeacher_AddedAt2 DEFAULT (GETDATE());

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'RemovedAt')
    ALTER TABLE dbo.ClassTeacher ADD RemovedAt SMALLDATETIME NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedByUserId')
    ALTER TABLE dbo.ClassTeacher ADD AddedByUserId INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'RemovedByUserId')
    ALTER TABLE dbo.ClassTeacher ADD RemovedByUserId INT NULL;

IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UX_ClassTeacher' AND parent_object_id = OBJECT_ID(N'dbo.ClassTeacher'))
    ALTER TABLE dbo.ClassTeacher DROP CONSTRAINT UX_ClassTeacher;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ClassTeacher' AND object_id = OBJECT_ID(N'dbo.ClassTeacher'))
    DROP INDEX UX_ClassTeacher ON dbo.ClassTeacher;
