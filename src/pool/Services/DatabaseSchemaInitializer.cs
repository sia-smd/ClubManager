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
        ("CompanyDomain.Create", """
            IF OBJECT_ID(N'dbo.CompanyDomain', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanyDomain (
                    Host VARCHAR(253) NOT NULL CONSTRAINT PK_CompanyDomain PRIMARY KEY,
                    CompanyId INT NOT NULL,
                    CONSTRAINT FK_CompanyDomain_Company FOREIGN KEY (CompanyId) REFERENCES dbo.Company(Id)
                );
                CREATE INDEX IX_CompanyDomain_CompanyId ON dbo.CompanyDomain(CompanyId);
            END
            """),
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
        ("CompanyServices.DurationDays.Backfill30", """
            IF OBJECT_ID(N'dbo.CompanyServices', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'DurationDays')
                UPDATE dbo.CompanyServices
                SET DurationDays = 30
                WHERE DurationDays IS NULL OR DurationDays <= 0;
            """),
        ("CompanyServices.StartDate.Add", """
            IF OBJECT_ID(N'dbo.CompanyServices', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'StartDate')
                ALTER TABLE dbo.CompanyServices ADD StartDate DATE NULL;
            """),
        ("CompanyServices.EndDate.Add", """
            IF OBJECT_ID(N'dbo.CompanyServices', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'EndDate')
                ALTER TABLE dbo.CompanyServices ADD EndDate DATE NULL;
            """),
        ("CompanyServices.StartEnd.Backfill", """
            IF OBJECT_ID(N'dbo.CompanyServices', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'StartDate')
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanyServices') AND name = 'EndDate')
            BEGIN
                UPDATE cs
                SET
                    cs.StartDate = anchor.StartDate,
                    cs.EndDate = DATEADD(
                        day,
                        ISNULL(NULLIF(cs.DurationDays, 0), 30),
                        anchor.StartDate)
                FROM dbo.CompanyServices cs
                CROSS APPLY (
                    SELECT COALESCE(
                        (
                            SELECT MIN(CAST(ucs.StartDate AS DATE))
                            FROM dbo.UserCompanyServices ucs
                            WHERE ucs.CompanyServiceId = cs.Id
                              AND ucs.StartDate > '19000101'
                        ),
                        CAST(cs.CreatedAt AS DATE),
                        DATEADD(day, -(ABS(CHECKSUM(cs.Id)) % 28), CAST(GETDATE() AS DATE))
                    ) AS StartDate
                ) anchor
                WHERE cs.StartDate IS NULL OR cs.EndDate IS NULL;

                UPDATE dbo.CompanyServices
                SET EndDate = DATEADD(day, ISNULL(NULLIF(DurationDays, 0), 30), StartDate)
                WHERE StartDate IS NOT NULL
                  AND (EndDate IS NULL OR EndDate < StartDate);
            END
            """),
        ("Users.ChatUserId", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = 'ChatUserId')
                ALTER TABLE dbo.Users ADD ChatUserId NVARCHAR(36) NULL;
            """),
        ("Users.IsSuperAdmin", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = 'IsSuperAdmin')
                ALTER TABLE dbo.Users ADD IsSuperAdmin BIT NOT NULL CONSTRAINT DF_Users_IsSuperAdmin DEFAULT (0);
            """),
        ("UserCompany.PromoteSuperAdminUsers", """
            UPDATE u
            SET u.IsSuperAdmin = 1
            FROM dbo.Users u
            INNER JOIN dbo.UserCompany uc ON uc.UserId = u.Id
            INNER JOIN dbo.Roles r ON r.Id = uc.RoleId
            WHERE r.RoleName = N'SuperAdmin';
            """),
        ("UserCompany.RemoveSuperAdminLinks", """
            DELETE uc
            FROM dbo.UserCompany uc
            INNER JOIN dbo.Roles r ON r.Id = uc.RoleId
            WHERE r.RoleName = N'SuperAdmin';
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
            """),
        ("SubscriptionCatalogItem.Create", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SubscriptionCatalogItem (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(100) NOT NULL,
                    Description NVARCHAR(500) NULL,
                    ItemType TINYINT NOT NULL,
                    Price DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_Price DEFAULT (0),
                    MembershipCredit DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_MembershipCredit DEFAULT (0),
                    SmsQuantity INT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_SmsQuantity DEFAULT (0),
                    EnablesChat BIT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_EnablesChat DEFAULT (0),
                    EnablesBot BIT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_EnablesBot DEFAULT (0),
                    IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_IsActive DEFAULT (1),
                    SortOrder INT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_SortOrder DEFAULT (0),
                    CreatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_CreatedAt DEFAULT (GETDATE())
                );
            END
            """),
        ("SubscriptionPackage.Create", """
            IF OBJECT_ID(N'dbo.SubscriptionPackage', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SubscriptionPackage (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(100) NOT NULL,
                    Description NVARCHAR(500) NULL,
                    Price DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionPackage_Price DEFAULT (0),
                    IsActive BIT NOT NULL CONSTRAINT DF_SubscriptionPackage_IsActive DEFAULT (1),
                    SortOrder INT NOT NULL CONSTRAINT DF_SubscriptionPackage_SortOrder DEFAULT (0),
                    CreatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_SubscriptionPackage_CreatedAt DEFAULT (GETDATE())
                );
            END
            """),
        ("SubscriptionPackageItem.Create", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SubscriptionPackageItem (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    PackageId INT NOT NULL,
                    CatalogItemId INT NOT NULL,
                    Quantity INT NOT NULL CONSTRAINT DF_SubscriptionPackageItem_Quantity DEFAULT (1),
                    CONSTRAINT FK_SubscriptionPackageItem_Package FOREIGN KEY (PackageId)
                        REFERENCES dbo.SubscriptionPackage(Id) ON DELETE CASCADE,
                    CONSTRAINT FK_SubscriptionPackageItem_CatalogItem FOREIGN KEY (CatalogItemId)
                        REFERENCES dbo.SubscriptionCatalogItem(Id)
                );
            END
            """),
        ("SubscriptionBasePricing.Create", """
            IF OBJECT_ID(N'dbo.SubscriptionBasePricing', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SubscriptionBasePricing (
                    Id INT NOT NULL PRIMARY KEY,
                    MembershipUnitPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_MembershipUnitPrice DEFAULT (1000000),
                    MembershipUnitCredit DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_MembershipUnitCredit DEFAULT (1000000),
                    SmsUnitPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_SmsUnitPrice DEFAULT (25000),
                    ChatUnitPricePerDay DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_ChatUnitPricePerDay DEFAULT (333333),
                    BotUnitPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_BotUnitPrice DEFAULT (10000000),
                    UpdatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_SubscriptionBasePricing_UpdatedAt DEFAULT (GETDATE())
                );
                INSERT INTO dbo.SubscriptionBasePricing (Id) VALUES (1);
            END
            """),
        ("SubscriptionBasePricing.BotUnitPrice", """
            IF OBJECT_ID(N'dbo.SubscriptionBasePricing', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionBasePricing') AND name = 'BotUnitPrice')
                ALTER TABLE dbo.SubscriptionBasePricing ADD BotUnitPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionBasePricing_BotUnitPrice DEFAULT (10000000);
            """),
        ("SubscriptionCatalogItem.EnablesBot", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'EnablesBot')
                ALTER TABLE dbo.SubscriptionCatalogItem ADD EnablesBot BIT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_EnablesBot DEFAULT (0);
            """),
        ("CompanySubscription.HasBot", """
            IF OBJECT_ID(N'dbo.CompanySubscription', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.CompanySubscription') AND name = 'HasBot')
                ALTER TABLE dbo.CompanySubscription ADD HasBot BIT NOT NULL CONSTRAINT DF_CompanySubscription_HasBot DEFAULT (0);
            """),
        ("SubscriptionCatalogItem.Quantity", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'Quantity')
                ALTER TABLE dbo.SubscriptionCatalogItem ADD Quantity INT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_Quantity DEFAULT (1);
            """),
        ("SubscriptionCatalogItem.DiscountType", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'DiscountType')
                ALTER TABLE dbo.SubscriptionCatalogItem ADD DiscountType TINYINT NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_DiscountType DEFAULT (0);
            """),
        ("SubscriptionCatalogItem.DiscountValue", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'DiscountValue')
                ALTER TABLE dbo.SubscriptionCatalogItem ADD DiscountValue DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_DiscountValue DEFAULT (0);
            """),
        ("SubscriptionCatalogItem.OriginalPrice", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'OriginalPrice')
                ALTER TABLE dbo.SubscriptionCatalogItem ADD OriginalPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionCatalogItem_OriginalPrice DEFAULT (0);
            """),
        ("SubscriptionCatalogItem.PricingBackfill", """
            IF OBJECT_ID(N'dbo.SubscriptionCatalogItem', N'U') IS NOT NULL
            BEGIN
                IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'OriginalPrice')
                    UPDATE dbo.SubscriptionCatalogItem
                    SET OriginalPrice = Price
                    WHERE OriginalPrice = 0 AND Price > 0;

                IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionCatalogItem') AND name = 'Quantity')
                    UPDATE dbo.SubscriptionCatalogItem
                    SET Quantity = CASE
                        WHEN ItemType = 2 AND SmsQuantity > 0 THEN SmsQuantity
                        WHEN ItemType = 1 AND MembershipCredit > 0 THEN CAST(MembershipCredit / 1000000 AS INT)
                        ELSE 1 END
                    WHERE Quantity <= 1;
            END
            """),
        ("SubscriptionPackageItem.DiscountType", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'DiscountType')
                ALTER TABLE dbo.SubscriptionPackageItem ADD DiscountType TINYINT NOT NULL CONSTRAINT DF_SubscriptionPackageItem_DiscountType DEFAULT (0);
            """),
        ("SubscriptionPackageItem.DiscountValue", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'DiscountValue')
                ALTER TABLE dbo.SubscriptionPackageItem ADD DiscountValue DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionPackageItem_DiscountValue DEFAULT (0);
            """),
        ("SubscriptionPackageItem.OriginalPrice", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'OriginalPrice')
                ALTER TABLE dbo.SubscriptionPackageItem ADD OriginalPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionPackageItem_OriginalPrice DEFAULT (0);
            """),
        ("SubscriptionPackageItem.FinalPrice", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'FinalPrice')
                ALTER TABLE dbo.SubscriptionPackageItem ADD FinalPrice DECIMAL(18,0) NOT NULL CONSTRAINT DF_SubscriptionPackageItem_FinalPrice DEFAULT (0);
            """),
        ("SubscriptionPackageItem.ItemType.Add", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'ItemType')
                ALTER TABLE dbo.SubscriptionPackageItem ADD ItemType TINYINT NULL;
            """),
        ("SubscriptionPackageItem.ItemType.Backfill", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem') AND name = 'ItemType')
            BEGIN
                UPDATE pi SET pi.ItemType = ci.ItemType
                FROM dbo.SubscriptionPackageItem pi
                INNER JOIN dbo.SubscriptionCatalogItem ci ON ci.Id = pi.CatalogItemId
                WHERE pi.ItemType IS NULL;
                UPDATE dbo.SubscriptionPackageItem SET ItemType = 1 WHERE ItemType IS NULL;
            END
            """),
        ("SubscriptionPackageItem.ItemType.Required", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND EXISTS (
                    SELECT 1 FROM sys.columns c
                    JOIN sys.types t ON c.user_type_id = t.user_type_id
                    WHERE c.object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem')
                      AND c.name = 'ItemType' AND c.is_nullable = 1)
            BEGIN
                UPDATE dbo.SubscriptionPackageItem SET ItemType = 1 WHERE ItemType IS NULL;
                ALTER TABLE dbo.SubscriptionPackageItem ALTER COLUMN ItemType TINYINT NOT NULL;
            END
            """),
        ("SubscriptionPackageItem.CatalogItemIdNullable", """
            IF OBJECT_ID(N'dbo.SubscriptionPackageItem', N'U') IS NOT NULL
               AND EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'dbo.SubscriptionPackageItem')
                      AND name = 'CatalogItemId' AND is_nullable = 0)
            BEGIN
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SubscriptionPackageItem_CatalogItem')
                    ALTER TABLE dbo.SubscriptionPackageItem DROP CONSTRAINT FK_SubscriptionPackageItem_CatalogItem;
                ALTER TABLE dbo.SubscriptionPackageItem ALTER COLUMN CatalogItemId INT NULL;
                ALTER TABLE dbo.SubscriptionPackageItem ADD CONSTRAINT FK_SubscriptionPackageItem_CatalogItem
                    FOREIGN KEY (CatalogItemId) REFERENCES dbo.SubscriptionCatalogItem(Id) ON DELETE SET NULL;
            END
            """),
        ("CompanySubscription.Create", """
            IF OBJECT_ID(N'dbo.CompanySubscription', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanySubscription (
                    CompanyId INT NOT NULL PRIMARY KEY,
                    MembershipBalance DECIMAL(18,0) NOT NULL CONSTRAINT DF_CompanySubscription_MembershipBalance DEFAULT (0),
                    DailyDeductionRate DECIMAL(18,0) NOT NULL CONSTRAINT DF_CompanySubscription_DailyDeductionRate DEFAULT (1000000),
                    SmsBalance INT NOT NULL CONSTRAINT DF_CompanySubscription_SmsBalance DEFAULT (0),
                    HasChat BIT NOT NULL CONSTRAINT DF_CompanySubscription_HasChat DEFAULT (0),
                    HasBot BIT NOT NULL CONSTRAINT DF_CompanySubscription_HasBot DEFAULT (0),
                    LastDailyDeductionDate DATE NULL,
                    UpdatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_CompanySubscription_UpdatedAt DEFAULT (GETDATE()),
                    CONSTRAINT FK_CompanySubscription_Company FOREIGN KEY (CompanyId)
                        REFERENCES dbo.Company(Id) ON DELETE CASCADE
                );
            END
            """),
        ("CompanyMembershipDeduction.Create", """
            IF OBJECT_ID(N'dbo.CompanyMembershipDeduction', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanyMembershipDeduction (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CompanyId INT NOT NULL,
                    Amount DECIMAL(18,0) NOT NULL,
                    BalanceAfter DECIMAL(18,0) NOT NULL,
                    DeductionDate DATE NOT NULL,
                    CreatedAt SMALLDATETIME NOT NULL CONSTRAINT DF_CompanyMembershipDeduction_CreatedAt DEFAULT (GETDATE()),
                    CONSTRAINT FK_CompanyMembershipDeduction_CompanySubscription FOREIGN KEY (CompanyId)
                        REFERENCES dbo.CompanySubscription(CompanyId)
                );
                CREATE INDEX IX_CompanyMembershipDeduction_Company_Date ON dbo.CompanyMembershipDeduction(CompanyId, DeductionDate);
            END
            """),
        ("CompanySmsLog.Create", """
            IF OBJECT_ID(N'dbo.CompanySmsLog', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanySmsLog (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CompanyId INT NOT NULL,
                    RecipientMobile VARCHAR(11) NULL,
                    MessageBody NVARCHAR(500) NULL,
                    SmsUnits INT NOT NULL CONSTRAINT DF_CompanySmsLog_SmsUnits DEFAULT (1),
                    SentAt SMALLDATETIME NOT NULL CONSTRAINT DF_CompanySmsLog_SentAt DEFAULT (GETDATE()),
                    SentByUserId INT NULL,
                    CONSTRAINT FK_CompanySmsLog_CompanySubscription FOREIGN KEY (CompanyId)
                        REFERENCES dbo.CompanySubscription(CompanyId),
                    CONSTRAINT FK_CompanySmsLog_SentBy FOREIGN KEY (SentByUserId)
                        REFERENCES dbo.Users(Id)
                );
                CREATE INDEX IX_CompanySmsLog_Company ON dbo.CompanySmsLog(CompanyId);
            END
            """),
        ("CompanySubscriptionPurchase.Create", """
            IF OBJECT_ID(N'dbo.CompanySubscriptionPurchase', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanySubscriptionPurchase (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CompanyId INT NOT NULL,
                    CatalogItemId INT NULL,
                    PackageId INT NULL,
                    Description NVARCHAR(200) NOT NULL,
                    Amount DECIMAL(18,0) NOT NULL,
                    PurchasedAt SMALLDATETIME NOT NULL CONSTRAINT DF_CompanySubscriptionPurchase_PurchasedAt DEFAULT (GETDATE()),
                    PurchasedByUserId INT NULL,
                    CONSTRAINT FK_CompanySubscriptionPurchase_Company FOREIGN KEY (CompanyId)
                        REFERENCES dbo.CompanySubscription(CompanyId),
                    CONSTRAINT FK_CompanySubscriptionPurchase_CatalogItem FOREIGN KEY (CatalogItemId)
                        REFERENCES dbo.SubscriptionCatalogItem(Id),
                    CONSTRAINT FK_CompanySubscriptionPurchase_Package FOREIGN KEY (PackageId)
                        REFERENCES dbo.SubscriptionPackage(Id),
                    CONSTRAINT FK_CompanySubscriptionPurchase_User FOREIGN KEY (PurchasedByUserId)
                        REFERENCES dbo.Users(Id)
                );
            END
            """),
        ("CompanySubscription.Backfill", """
            INSERT INTO dbo.CompanySubscription (CompanyId, MembershipBalance, DailyDeductionRate, SmsBalance, HasChat, HasBot)
            SELECT c.Id, 0, 1000000, 0, 0, 0
            FROM dbo.Company c
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.CompanySubscription cs WHERE cs.CompanyId = c.Id
            );
            """),
        ("UserOridinaryCompany.MigrateToUserCompany", """
            IF OBJECT_ID(N'dbo.UserOridinaryCompany', N'U') IS NOT NULL
               AND OBJECT_ID(N'dbo.UserCompany', N'U') IS NOT NULL
            BEGIN
                DECLARE @MemberRoleId INT =
                    (SELECT TOP 1 Id FROM dbo.Roles WHERE RoleName = N'Member' AND (IsActive IS NULL OR IsActive = 1) ORDER BY Id);

                IF @MemberRoleId IS NOT NULL
                BEGIN
                    INSERT INTO dbo.UserCompany (UserId, CompanyId, UnitId, RoleId, IsActive, CreateDate)
                    SELECT
                        o.UserId,
                        o.CompanyId,
                        u.Id,
                        @MemberRoleId,
                        1,
                        GETDATE()
                    FROM dbo.UserOridinaryCompany o
                    CROSS APPLY (
                        SELECT TOP 1 un.Id
                        FROM dbo.Units un
                        WHERE un.CompanyId = o.CompanyId
                          AND (un.IsActive IS NULL OR un.IsActive = 1)
                        ORDER BY un.Id
                    ) u
                    WHERE o.IsActive = 1
                      AND NOT EXISTS (
                          SELECT 1
                          FROM dbo.UserCompany uc
                          WHERE uc.UserId = o.UserId AND uc.CompanyId = o.CompanyId
                      )
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.Users usr WHERE usr.Id = o.UserId AND usr.IsSuperAdmin = 1
                      );
                END
            END
            """),
        ("UserOridinaryCompany.Drop", """
            IF OBJECT_ID(N'dbo.UserOridinaryCompany', N'U') IS NOT NULL
            BEGIN
                DECLARE @fk NVARCHAR(256);
                DECLARE fk_cursor CURSOR LOCAL FAST_FORWARD FOR
                    SELECT name FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.UserOridinaryCompany');
                OPEN fk_cursor;
                FETCH NEXT FROM fk_cursor INTO @fk;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    EXEC(N'ALTER TABLE dbo.UserOridinaryCompany DROP CONSTRAINT [' + @fk + N']');
                    FETCH NEXT FROM fk_cursor INTO @fk;
                END
                CLOSE fk_cursor;
                DEALLOCATE fk_cursor;

                DROP TABLE dbo.UserOridinaryCompany;
            END
            """),
        ("Permission.Create", """
            IF OBJECT_ID(N'dbo.Permission', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Permission (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Code NVARCHAR(100) NOT NULL,
                    Title NVARCHAR(150) NULL,
                    IsActive BIT NOT NULL CONSTRAINT DF_Permission_IsActive DEFAULT (1),
                    CONSTRAINT UQ_Permission_Code UNIQUE (Code)
                );
            END
            """),
        ("RolePermission.Create", """
            IF OBJECT_ID(N'dbo.RolePermission', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.RolePermission (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    RoleId INT NOT NULL,
                    PermissionId INT NOT NULL,
                    CONSTRAINT UQ_RolePermission_Role_Permission UNIQUE (RoleId, PermissionId),
                    CONSTRAINT FK_RolePermission_Role FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id),
                    CONSTRAINT FK_RolePermission_Permission FOREIGN KEY (PermissionId) REFERENCES dbo.Permission(Id)
                );
            END
            """),
        ("UserPayment.Create", """
            IF OBJECT_ID(N'dbo.UserPayment', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.UserPayment (
                    Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    UserId INT NOT NULL,
                    UserCompanyServiceId INT NOT NULL,
                    Amount BIGINT NOT NULL,
                    Total BIGINT NOT NULL CONSTRAINT DF_UserPayment_Total DEFAULT (0),
                    CreateDate SMALLDATETIME NOT NULL CONSTRAINT DF_UserPayment_CreateDate DEFAULT (GETDATE()),
                    CONSTRAINT FK_UserPayment_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
                    CONSTRAINT FK_UserPayment_UserCompanyService FOREIGN KEY (UserCompanyServiceId)
                        REFERENCES dbo.UserCompanyServices(Id)
                );
                CREATE INDEX IX_UserPayment_UserId ON dbo.UserPayment(UserId);
                CREATE INDEX IX_UserPayment_UserCompanyServiceId ON dbo.UserPayment(UserCompanyServiceId);
            END
            """),
        ("Credit.ReceiptImagePath", """
            IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Credit') AND name = 'ReceiptImagePath')
                ALTER TABLE dbo.Credit ADD ReceiptImagePath NVARCHAR(260) NULL;
            """),
        ("DebtPaymentRequest.Create", """
            IF OBJECT_ID(N'dbo.DebtPaymentRequest', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DebtPaymentRequest (
                    Id BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CompanyId INT NOT NULL,
                    UserId INT NOT NULL,
                    UserCompanyServiceId INT NOT NULL,
                    Amount BIGINT NOT NULL,
                    DebtAtSubmit BIGINT NOT NULL CONSTRAINT DF_DebtPaymentRequest_DebtAtSubmit DEFAULT (0),
                    ReceiptImagePath NVARCHAR(260) NOT NULL,
                    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_DebtPaymentRequest_Status DEFAULT (N'Pending'),
                    CreateDate SMALLDATETIME NOT NULL CONSTRAINT DF_DebtPaymentRequest_CreateDate DEFAULT (GETDATE()),
                    ReviewedByUserId INT NULL,
                    ReviewedAt SMALLDATETIME NULL,
                    ReviewNote NVARCHAR(300) NULL,
                    CreditId BIGINT NULL,
                    CONSTRAINT FK_DebtPaymentRequest_Company FOREIGN KEY (CompanyId) REFERENCES dbo.Company(Id),
                    CONSTRAINT FK_DebtPaymentRequest_User FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),
                    CONSTRAINT FK_DebtPaymentRequest_UserCompanyService FOREIGN KEY (UserCompanyServiceId)
                        REFERENCES dbo.UserCompanyServices(Id),
                    CONSTRAINT FK_DebtPaymentRequest_ReviewedByUser FOREIGN KEY (ReviewedByUserId) REFERENCES dbo.Users(Id),
                    CONSTRAINT FK_DebtPaymentRequest_Credit FOREIGN KEY (CreditId) REFERENCES dbo.Credit(Id)
                );
                CREATE INDEX IX_DebtPaymentRequest_CompanyId ON dbo.DebtPaymentRequest(CompanyId);
                CREATE INDEX IX_DebtPaymentRequest_Status ON dbo.DebtPaymentRequest(Status);
                CREATE INDEX IX_DebtPaymentRequest_UserCompanyServiceId ON dbo.DebtPaymentRequest(UserCompanyServiceId);
            END
            """),
        ("DebtPaymentRequest.DebtAtSubmit", """
            IF OBJECT_ID(N'dbo.DebtPaymentRequest', N'U') IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.DebtPaymentRequest') AND name = 'DebtAtSubmit')
                ALTER TABLE dbo.DebtPaymentRequest ADD DebtAtSubmit BIGINT NOT NULL
                    CONSTRAINT DF_DebtPaymentRequest_DebtAtSubmit DEFAULT (0);
            """),
        ("UserPayment.DropTrigger_RecalcTotal", """
            IF OBJECT_ID(N'dbo.TR_UserPayment_RecalcTotal', N'TR') IS NOT NULL
                DROP TRIGGER dbo.TR_UserPayment_RecalcTotal;
            """),
        ("UserPayment.CreateTrigger_RecalcTotal", """
            CREATE TRIGGER dbo.TR_UserPayment_RecalcTotal
            ON dbo.UserPayment
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF TRIGGER_NESTLEVEL() > 1
                    RETURN;

                ;WITH AffectedUsers AS (
                    SELECT UserId FROM inserted
                    UNION
                    SELECT UserId FROM deleted
                )
                UPDATE up
                SET Total = ISNULL(sums.SumAmount, 0)
                FROM dbo.UserPayment up
                INNER JOIN AffectedUsers au ON au.UserId = up.UserId
                OUTER APPLY (
                    SELECT SUM(Amount) AS SumAmount
                    FROM dbo.UserPayment
                    WHERE UserId = up.UserId
                ) sums;
            END
            """)
        ,
        ("CompanyBotSetup.Create", """
            IF OBJECT_ID(N'dbo.CompanyBotSetup', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.CompanyBotSetup (
                    CompanyId INT NOT NULL PRIMARY KEY,
                    Mode TINYINT NOT NULL CONSTRAINT DF_CompanyBotSetup_Mode DEFAULT (1),
                    Status TINYINT NOT NULL CONSTRAINT DF_CompanyBotSetup_Status DEFAULT (0),
                    Platform INT NOT NULL CONSTRAINT DF_CompanyBotSetup_Platform DEFAULT (2),
                    DisplayName NVARCHAR(100) NULL,
                    Username NVARCHAR(80) NULL,
                    SocialBotId UNIQUEIDENTIFIER NULL,
                    RequestNote NVARCHAR(500) NULL,
                    RequestedAt DATETIME NULL,
                    ResolvedAt DATETIME NULL,
                    ResolvedByUserId INT NULL,
                    AdminNote NVARCHAR(500) NULL,
                    UpdatedAt DATETIME NOT NULL CONSTRAINT DF_CompanyBotSetup_UpdatedAt DEFAULT (GETDATE()),
                    CONSTRAINT FK_CompanyBotSetup_Company FOREIGN KEY (CompanyId)
                        REFERENCES dbo.Company(Id),
                    CONSTRAINT FK_CompanyBotSetup_ResolvedByUser FOREIGN KEY (ResolvedByUserId)
                        REFERENCES dbo.Users(Id)
                );
            END
            """),
        ("SystemBotSetting.Create", """
            IF OBJECT_ID(N'dbo.SystemBotSetting', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SystemBotSetting (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    IsEnabled BIT NOT NULL CONSTRAINT DF_SystemBotSetting_IsEnabled DEFAULT (0),
                    Platform INT NOT NULL CONSTRAINT DF_SystemBotSetting_Platform DEFAULT (2),
                    Name NVARCHAR(100) NOT NULL CONSTRAINT DF_SystemBotSetting_Name DEFAULT (N'ربات سامانه'),
                    Username NVARCHAR(80) NULL,
                    Token NVARCHAR(300) NOT NULL CONSTRAINT DF_SystemBotSetting_Token DEFAULT (N''),
                    SocialBotId UNIQUEIDENTIFIER NULL,
                    UpdatedAt DATETIME NOT NULL CONSTRAINT DF_SystemBotSetting_UpdatedAt DEFAULT (GETDATE()),
                    UpdatedByUserId INT NULL,
                    CONSTRAINT FK_SystemBotSetting_UpdatedByUser FOREIGN KEY (UpdatedByUserId)
                        REFERENCES dbo.Users(Id)
                );
            END
            """),
        ("SystemBotSetting.Identity", """
            -- فقط وقتی جدول قدیمی بدون IDENTITY است؛ در تراکنش و با چک نهایی rename
            IF OBJECT_ID(N'dbo.SystemBotSetting', N'U') IS NOT NULL
               AND OBJECT_ID(N'dbo.SystemBotSetting_New', N'U') IS NULL
               AND EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'dbo.SystemBotSetting')
                      AND name = 'Id' AND is_identity = 0
               )
            BEGIN
                BEGIN TRY
                    BEGIN TRANSACTION;

                    CREATE TABLE dbo.SystemBotSetting_New (
                        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        IsEnabled BIT NOT NULL CONSTRAINT DF_SystemBotSetting_IsEnabled_New DEFAULT (0),
                        Platform INT NOT NULL CONSTRAINT DF_SystemBotSetting_Platform_New DEFAULT (2),
                        Name NVARCHAR(100) NOT NULL CONSTRAINT DF_SystemBotSetting_Name_New DEFAULT (N'ربات سامانه'),
                        Username NVARCHAR(80) NULL,
                        Token NVARCHAR(300) NOT NULL CONSTRAINT DF_SystemBotSetting_Token_New DEFAULT (N''),
                        SocialBotId UNIQUEIDENTIFIER NULL,
                        UpdatedAt DATETIME NOT NULL CONSTRAINT DF_SystemBotSetting_UpdatedAt_New DEFAULT (GETDATE()),
                        UpdatedByUserId INT NULL
                    );

                    SET IDENTITY_INSERT dbo.SystemBotSetting_New ON;
                    INSERT INTO dbo.SystemBotSetting_New
                        (Id, IsEnabled, Platform, Name, Username, Token, SocialBotId, UpdatedAt, UpdatedByUserId)
                    SELECT Id, IsEnabled, Platform, Name, Username, Token, SocialBotId, UpdatedAt, UpdatedByUserId
                    FROM dbo.SystemBotSetting;
                    SET IDENTITY_INSERT dbo.SystemBotSetting_New OFF;

                    DECLARE @fk NVARCHAR(200);
                    SELECT TOP 1 @fk = fk.name
                    FROM sys.foreign_keys fk
                    WHERE fk.parent_object_id = OBJECT_ID(N'dbo.SystemBotSetting');
                    IF @fk IS NOT NULL
                        EXEC(N'ALTER TABLE dbo.SystemBotSetting DROP CONSTRAINT [' + @fk + N']');

                    DROP TABLE dbo.SystemBotSetting;
                    EXEC sp_rename N'dbo.SystemBotSetting_New', N'SystemBotSetting';

                    IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
                       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_SystemBotSetting_UpdatedByUser')
                    BEGIN
                        ALTER TABLE dbo.SystemBotSetting ADD CONSTRAINT FK_SystemBotSetting_UpdatedByUser
                            FOREIGN KEY (UpdatedByUserId) REFERENCES dbo.Users(Id);
                    END

                    COMMIT TRANSACTION;
                END TRY
                BEGIN CATCH
                    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                    IF OBJECT_ID(N'dbo.SystemBotSetting_New', N'U') IS NOT NULL
                        DROP TABLE dbo.SystemBotSetting_New;
                    THROW;
                END CATCH
            END
            """),
        ("SystemBotSetting.EnsureExists", """
            IF OBJECT_ID(N'dbo.SystemBotSetting', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.SystemBotSetting (
                    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    IsEnabled BIT NOT NULL CONSTRAINT DF_SystemBotSetting_IsEnabled DEFAULT (0),
                    Platform INT NOT NULL CONSTRAINT DF_SystemBotSetting_Platform DEFAULT (2),
                    Name NVARCHAR(100) NOT NULL CONSTRAINT DF_SystemBotSetting_Name DEFAULT (N'ربات سامانه'),
                    Username NVARCHAR(80) NULL,
                    Token NVARCHAR(300) NOT NULL CONSTRAINT DF_SystemBotSetting_Token DEFAULT (N''),
                    SocialBotId UNIQUEIDENTIFIER NULL,
                    UpdatedAt DATETIME NOT NULL CONSTRAINT DF_SystemBotSetting_UpdatedAt DEFAULT (GETDATE()),
                    UpdatedByUserId INT NULL,
                    CONSTRAINT FK_SystemBotSetting_UpdatedByUser FOREIGN KEY (UpdatedByUserId)
                        REFERENCES dbo.Users(Id)
                );
            END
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
