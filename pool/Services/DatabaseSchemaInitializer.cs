using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Services;

public static class DatabaseSchemaInitializer
{
    public static async Task ApplyAllUpdatesAsync(PoolManagerContext db, ILogger? logger = null)
    {
        db.Database.SetCommandTimeout(120);
        await db.Database.EnsureCreatedAsync();
        await EnsureCustomerSessionsSchemaAsync(db, logger);
        await EnsureUserCompanyCompanyForeignKeyAsync(db, logger);
        logger?.LogInformation("Database schema update completed.");
    }

    public static async Task EnsureCustomerSessionsSchemaAsync(PoolManagerContext db, ILogger? logger = null)
    {
        await RunStepsAsync(db, logger, MigrationSteps);
    }

    public static async Task EnsureClassScheduleSchemaAsync(PoolManagerContext db, ILogger? logger = null)
    {
        await RunStepsAsync(db, logger, MigrationSteps.Where(s => s.Name.StartsWith("ClassSchedule", StringComparison.Ordinal)));
    }

    public static async Task EnsureClassTeacherSchemaAsync(PoolManagerContext db, ILogger? logger = null)
    {
        await RunStepsAsync(db, logger, MigrationSteps.Where(s => s.Name.StartsWith("ClassTeacher", StringComparison.Ordinal)));
    }

    private static async Task RunStepsAsync(
        PoolManagerContext db,
        ILogger? logger,
        IEnumerable<(string Name, string Sql)> steps)
    {
        foreach (var (name, sql) in steps)
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(sql);
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Migration step failed: {Step}", name);
            }
        }
    }

    private static readonly (string Name, string Sql)[] MigrationSteps =
    [
        ("Credit.CustomerUserId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'CustomerUserId')
                ALTER TABLE dbo.Credit ADD CustomerUserId INT NULL;
            """),
        ("Credit.UserCompanyServiceId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'UserCompanyServiceId')
                ALTER TABLE dbo.Credit ADD UserCompanyServiceId INT NULL;
            """),
        ("Credit.FK_CustomerUser", """
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Credit_CustomerUser')
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'CustomerUserId')
                ALTER TABLE dbo.Credit ADD CONSTRAINT FK_Credit_CustomerUser
                    FOREIGN KEY (CustomerUserId) REFERENCES dbo.Users(Id);
            """),
        ("Credit.FK_UserCompanyService", """
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Credit_UserCompanyService')
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'UserCompanyServiceId')
                ALTER TABLE dbo.Credit ADD CONSTRAINT FK_Credit_UserCompanyService
                    FOREIGN KEY (UserCompanyServiceId) REFERENCES dbo.UserCompanyServices(Id);
            """),
        ("UserSession.Create", """
            IF OBJECT_ID(N'dbo.UserSession', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.UserSession (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    UserCompanyServiceId INT NOT NULL,
                    SessionNumber INT NOT NULL,
                    ScheduledDate DATE NULL,
                    StartTime TIME NULL,
                    EndTime TIME NULL,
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
            """),
        ("UserSession.Times", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.UserSession') AND name = 'StartTime')
                ALTER TABLE dbo.UserSession ADD StartTime TIME NULL, EndTime TIME NULL;
            """),
        ("ClassSchedule.Create", """
            IF OBJECT_ID(N'dbo.ClassSchedule', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.ClassSchedule (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CompanyServiceId INT NOT NULL,
                    StartTime TIME NOT NULL,
                    EndTime TIME NOT NULL,
                    CONSTRAINT FK_ClassSchedule_CompanyServices FOREIGN KEY (CompanyServiceId)
                        REFERENCES dbo.CompanyServices(Id)
                );
                CREATE UNIQUE INDEX UX_ClassSchedule_CompanyServiceId ON dbo.ClassSchedule(CompanyServiceId);
            END
            """),
        ("ClassScheduleDay.Create", """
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
            """),
        ("ClassScheduleDay.Migrate", """
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
               AND OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NOT NULL
            BEGIN
                EXEC(N'
                    INSERT INTO dbo.ClassScheduleDay (ClassScheduleId, DayOfWeek)
                    SELECT cs.Id, cs.DayOfWeek FROM dbo.ClassSchedule cs
                    WHERE cs.DayOfWeek IS NOT NULL
                      AND NOT EXISTS (
                        SELECT 1 FROM dbo.ClassScheduleDay d
                        WHERE d.ClassScheduleId = cs.Id AND d.DayOfWeek = cs.DayOfWeek
                    );
                ');
            END
            """),
        ("ClassSchedule.LegacyDayNullable", """
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
            BEGIN
                ALTER TABLE dbo.ClassSchedule ALTER COLUMN DayOfWeek INT NULL;
            END
            """),
        ("ClassSchedule.DropLegacyDayOfWeek", """
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassSchedule') AND name = 'DayOfWeek')
               AND OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NOT NULL
            BEGIN
                ALTER TABLE dbo.ClassSchedule DROP COLUMN DayOfWeek;
            END
            """),
        ("ClassTeacher.Create", """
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
            """),
        ("ClassTeacher.StartDate", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'StartDate')
                ALTER TABLE dbo.ClassTeacher ADD StartDate DATE NOT NULL
                    CONSTRAINT DF_ClassTeacher_StartDate2 DEFAULT (CAST(GETDATE() AS DATE));
            """),
        ("ClassTeacher.EndDate", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'EndDate')
                ALTER TABLE dbo.ClassTeacher ADD EndDate DATE NULL;
            """),
        ("ClassTeacher.AddedAt", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedAt')
                ALTER TABLE dbo.ClassTeacher ADD AddedAt SMALLDATETIME NOT NULL
                    CONSTRAINT DF_ClassTeacher_AddedAt2 DEFAULT (GETDATE());
            """),
        ("ClassTeacher.RemovedAt", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'RemovedAt')
                ALTER TABLE dbo.ClassTeacher ADD RemovedAt SMALLDATETIME NULL;
            """),
        ("ClassTeacher.AddedByUserId", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedByUserId')
                ALTER TABLE dbo.ClassTeacher ADD AddedByUserId INT NULL;
            """),
        ("ClassTeacher.RemovedByUserId", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'RemovedByUserId')
                ALTER TABLE dbo.ClassTeacher ADD RemovedByUserId INT NULL;
            """),
        ("ClassTeacher.FK_AddedBy", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ClassTeacher_AddedBy')
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedByUserId')
                ALTER TABLE dbo.ClassTeacher ADD CONSTRAINT FK_ClassTeacher_AddedBy
                    FOREIGN KEY (AddedByUserId) REFERENCES dbo.Users(Id);
            """),
        ("ClassTeacher.FK_RemovedBy", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ClassTeacher_RemovedBy')
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'RemovedByUserId')
                ALTER TABLE dbo.ClassTeacher ADD CONSTRAINT FK_ClassTeacher_RemovedBy
                    FOREIGN KEY (RemovedByUserId) REFERENCES dbo.Users(Id);
            """),
        ("ClassTeacher.DropUniqueConstraint", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UX_ClassTeacher' AND parent_object_id = OBJECT_ID(N'dbo.ClassTeacher'))
                ALTER TABLE dbo.ClassTeacher DROP CONSTRAINT UX_ClassTeacher;
            """),
        ("ClassTeacher.DropUniqueIndex", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ClassTeacher' AND object_id = OBJECT_ID(N'dbo.ClassTeacher'))
                DROP INDEX UX_ClassTeacher ON dbo.ClassTeacher;
            """),
        ("ClassTeacher.BackfillDates", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'StartDate')
                UPDATE dbo.ClassTeacher SET StartDate = CAST(GETDATE() AS DATE) WHERE StartDate IS NULL;
            """),
        ("ClassTeacher.BackfillAddedAt", """
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.ClassTeacher') AND name = 'AddedAt')
                UPDATE dbo.ClassTeacher SET AddedAt = GETDATE() WHERE AddedAt IS NULL;
            """),
        ("Company.ChatChannelId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Company') AND name = 'ChatChannelId')
                ALTER TABLE dbo.Company ADD ChatChannelId NVARCHAR(36) NULL;
            """),
        ("CompanyServices.ChatGroupId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'ChatGroupId')
                ALTER TABLE dbo.CompanyServices ADD ChatGroupId NVARCHAR(36) NULL;
            """),
        ("Users.ChatUserId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = 'ChatUserId')
                ALTER TABLE dbo.Users ADD ChatUserId NVARCHAR(36) NULL;
            """),
        ("ChatSyncJob.Create", """
            IF OBJECT_ID(N'dbo.ChatSyncJob', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.ChatSyncJob (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    JobType VARCHAR(50) NOT NULL,
                    EntityId INT NOT NULL,
                    CompanyId INT NULL,
                    Status VARCHAR(20) NOT NULL CONSTRAINT DF_ChatSyncJob_Status DEFAULT ('Pending'),
                    AttemptCount INT NOT NULL CONSTRAINT DF_ChatSyncJob_AttemptCount DEFAULT (0),
                    LastError NVARCHAR(1000) NULL,
                    CreatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_ChatSyncJob_CreatedAt DEFAULT (GETDATE()),
                    UpdatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_ChatSyncJob_UpdatedAt DEFAULT (GETDATE()),
                    LastAttemptAt SMALLDATETIME NULL,
                    NextAttemptAt SMALLDATETIME NULL,
                    CompletedAt SMALLDATETIME NULL
                );
            END
            """),
        ("ChatSyncJob.Index.JobTypeEntityStatus", """
            IF OBJECT_ID(N'dbo.ChatSyncJob', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChatSyncJob_JobType_Entity_Status' AND object_id = OBJECT_ID(N'dbo.ChatSyncJob'))
                CREATE INDEX IX_ChatSyncJob_JobType_Entity_Status ON dbo.ChatSyncJob(JobType, EntityId, Status);
            """),
        ("ChatSyncJob.Index.StatusNextAttemptAt", """
            IF OBJECT_ID(N'dbo.ChatSyncJob', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChatSyncJob_Status_NextAttemptAt' AND object_id = OBJECT_ID(N'dbo.ChatSyncJob'))
                CREATE INDEX IX_ChatSyncJob_Status_NextAttemptAt ON dbo.ChatSyncJob(Status, NextAttemptAt);
            """),
        ("Roles.IsActive", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Roles') AND name = 'IsActive')
                ALTER TABLE dbo.Roles ADD IsActive BIT NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1);
            """)
    ];

    public static async Task EnsureUserCompanyCompanyForeignKeyAsync(PoolManagerContext db, ILogger? logger = null)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync("""
                IF OBJECT_ID(N'dbo.UserCompany', N'U') IS NOT NULL
                   AND OBJECT_ID(N'dbo.Company', N'U') IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_UserCompany_Company')
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM dbo.UserCompany uc
                        LEFT JOIN dbo.Company c ON c.Id = uc.CompanyId
                        WHERE c.Id IS NULL
                    )
                        THROW 50001, N'رکورد UserCompany با CompanyId نامعتبر وجود دارد. ابتدا دیتابیس را reset کنید.', 1;

                    ALTER TABLE dbo.UserCompany
                        ADD CONSTRAINT FK_UserCompany_Company
                        FOREIGN KEY (CompanyId) REFERENCES dbo.Company(Id);
                END
                """);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "FK_UserCompany_Company migration failed");
        }
    }
}
