using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using pool.Helper;

namespace pool.Models;

public partial class PoolManagerContext : DbContext
{
    public PoolManagerContext()
    {
    }

    public PoolManagerContext(DbContextOptions<PoolManagerContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Bank> Banks { get; set; }

    public virtual DbSet<BuffetItem> BuffetItems { get; set; }

    public virtual DbSet<Chart> Charts { get; set; }

    public virtual DbSet<ChatSyncJob> ChatSyncJobs { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public DbSet<CompanyDomain> CompanyDomains { get; set; }

    public virtual DbSet<CompanyService> CompanyServices { get; set; }

    public virtual DbSet<Credit> Credits { get; set; }

    public virtual DbSet<CreditDetail> CreditDetails { get; set; }

    public virtual DbSet<DiscountSite> DiscountSites { get; set; }

    public virtual DbSet<Message> Messages { get; set; }

    public virtual DbSet<PaidType> PaidTypes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Permission> Permissions { get; set; }

    public virtual DbSet<RolePermission> RolePermissions { get; set; }

    public virtual DbSet<TypeService> TypeServices { get; set; }

    public virtual DbSet<Unit> Units { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserCompany> UserCompanies { get; set; }

    public virtual DbSet<UserCompanyService> UserCompanyServices { get; set; }

    public virtual DbSet<UserPayment> UserPayments { get; set; }

    public virtual DbSet<DebtPaymentRequest> DebtPaymentRequests { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    public virtual DbSet<ClassSchedule> ClassSchedules { get; set; }

    public virtual DbSet<ClassScheduleDay> ClassScheduleDays { get; set; }

    public virtual DbSet<ClassTeacher> ClassTeachers { get; set; }

    public virtual DbSet<SubscriptionCatalogItem> SubscriptionCatalogItems { get; set; }

    public virtual DbSet<SubscriptionBasePricing> SubscriptionBasePricings { get; set; }

    public virtual DbSet<SubscriptionPackage> SubscriptionPackages { get; set; }

    public virtual DbSet<SubscriptionPackageItem> SubscriptionPackageItems { get; set; }

    public virtual DbSet<CompanySubscription> CompanySubscriptions { get; set; }

    public virtual DbSet<CompanyMembershipDeduction> CompanyMembershipDeductions { get; set; }

    public virtual DbSet<CompanySmsLog> CompanySmsLogs { get; set; }

    public virtual DbSet<CompanySubscriptionPurchase> CompanySubscriptionPurchases { get; set; }

    public virtual DbSet<CompanyBotSetup> CompanyBotSetups { get; set; }

    public virtual DbSet<SystemBotSetting> SystemBotSettings { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Connection string comes from appsettings via Program.cs (AddDbContext).
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bank>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Company).WithMany(p => p.Banks).HasConstraintName("FK_Bank_Company");
        });

        modelBuilder.Entity<BuffetItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__BuffetIt__3214EC0766FBE1AA");

            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MinStockQuantity).HasDefaultValue(0);

            entity.HasOne(d => d.Company).WithMany(p => p.BuffetItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BuffetItems_Company");
        });

        modelBuilder.Entity<Chart>(entity =>
        {
            entity.Property(e => e.ChartPercent).HasDefaultValue(1.00m);
        });

        modelBuilder.Entity<ChatSyncJob>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status).HasDefaultValue(ChatSyncJobStatus.Pending);
            entity.HasIndex(e => new { e.JobType, e.EntityId, e.Status })
                .HasDatabaseName("IX_ChatSyncJob_JobType_Entity_Status");
            entity.HasIndex(e => new { e.Status, e.NextAttemptAt })
                .HasDatabaseName("IX_ChatSyncJob_Status_NextAttemptAt");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<CompanyService>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__CompanyS__C51BB00AA97447B2");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.DurationDays).HasDefaultValue(30);
            entity.Property(e => e.StartDate).HasColumnType("date");
            entity.Property(e => e.EndDate).HasColumnType("date");

            entity.HasOne(d => d.Company).WithMany(p => p.CompanyServices)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CompanyServices_Company");
        });

        modelBuilder.Entity<Credit>(entity =>
        {
            entity.HasOne(d => d.Bank).WithMany(p => p.Credits).HasConstraintName("FK_Credit_Bank");

            entity.HasOne(d => d.CompanyService).WithMany(p => p.Credits).HasConstraintName("FK_Credit_CompanyServices");

            entity.HasOne(d => d.DiscountSite).WithMany(p => p.Credits).HasConstraintName("FK_Credit_DiscountSites");

            entity.HasOne(d => d.PaidType).WithMany(p => p.Credits).HasConstraintName("FK_Credit_PaidType");

            entity.HasOne(d => d.Type).WithMany(p => p.Credits).HasConstraintName("FK_Credit_TypeService");

            entity.HasOne(d => d.CustomerUser).WithMany(p => p.CustomerCredits)
                .HasConstraintName("FK_Credit_CustomerUser");

            entity.HasOne(d => d.UserCompanyService).WithMany()
                .HasForeignKey(d => d.UserCompanyServiceId)
                .HasConstraintName("FK_Credit_UserCompanyService");
        });

        modelBuilder.Entity<CreditDetail>(entity =>
        {
            entity.HasOne(d => d.BuffetItem).WithMany(p => p.CreditDetails)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CreditDetail_BuffetItems");

            entity.HasOne(d => d.Credit).WithMany(p => p.CreditDetails)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CreditDetail_Credit");
        });

        modelBuilder.Entity<DiscountSite>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Discount__B9DCB963285E31DE");

            entity.HasOne(d => d.Company).WithMany(p => p.DiscountSites).HasConstraintName("FK_DiscountSites_Company");
        });

        modelBuilder.Entity<Message>(entity =>
        {
            entity.Property(e => e.CreationDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<PaidType>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.Property(e => e.Id).ValueGeneratedNever();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<UserCompany>(entity =>
        {
            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);

            entity.HasOne(d => d.Role).WithMany(p => p.UserCompanies)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserCompany_Roles");

            entity.HasOne(d => d.Unit).WithMany(p => p.UserCompanies)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserCompany_Units");

            entity.HasOne(d => d.User).WithMany(p => p.UserCompanies)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserCompany_Users");

            entity.HasOne(d => d.Company).WithMany(p => p.UserCompanies)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserCompany_Company");
        });

        modelBuilder.Entity<UserCompanyService>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__UserComp__3214EC076795F75A");

            entity.Property(e => e.PaymentStatus).HasDefaultValue(EnrollmentPaymentStatus.Paid);
            entity.Property(e => e.PurchaseDate).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.CompanyService).WithMany(p => p.UserCompanyServices)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserCompanyServices_CompanyServices");

            entity.HasOne(d => d.User).WithMany(p => p.UserCompanyServices).HasConstraintName("FK_UserCompanyServices_Users");
        });

        modelBuilder.Entity<UserPayment>(entity =>
        {
            // SQL Server rejects INSERT/UPDATE ... OUTPUT when the table has triggers.
            entity.ToTable(tb => tb.HasTrigger("TR_UserPayment_RecalcTotal"));

            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Total).HasDefaultValue(0L);

            entity.HasIndex(e => e.UserId).HasDatabaseName("IX_UserPayment_UserId");
            entity.HasIndex(e => e.UserCompanyServiceId).HasDatabaseName("IX_UserPayment_UserCompanyServiceId");

            entity.HasOne(d => d.User).WithMany(p => p.UserPayments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserPayment_Users");

            entity.HasOne(d => d.UserCompanyService).WithMany(p => p.UserPayments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserPayment_UserCompanyService");
        });

        modelBuilder.Entity<DebtPaymentRequest>(entity =>
        {
            entity.Property(e => e.Status).HasDefaultValue(DebtPaymentRequestStatus.Pending);
            entity.Property(e => e.CreateDate).HasDefaultValueSql("(getdate())");

            entity.HasIndex(e => e.CompanyId).HasDatabaseName("IX_DebtPaymentRequest_CompanyId");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_DebtPaymentRequest_Status");
            entity.HasIndex(e => e.UserCompanyServiceId).HasDatabaseName("IX_DebtPaymentRequest_UserCompanyServiceId");

            entity.HasOne(d => d.Company).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DebtPaymentRequest_Company");

            entity.HasOne(d => d.User).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DebtPaymentRequest_User");

            entity.HasOne(d => d.UserCompanyService).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DebtPaymentRequest_UserCompanyService");

            entity.HasOne(d => d.ReviewedByUser).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DebtPaymentRequest_ReviewedByUser");

            entity.HasOne(d => d.Credit).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DebtPaymentRequest_Credit");
        });

        modelBuilder.Entity<ClassSchedule>(entity =>
        {
            entity.HasIndex(e => e.CompanyServiceId).IsUnique();

            entity.HasOne(d => d.CompanyService).WithOne(p => p.ClassSchedule)
                .HasForeignKey<ClassSchedule>(d => d.CompanyServiceId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<ClassScheduleDay>(entity =>
        {
            entity.HasIndex(e => new { e.ClassScheduleId, e.DayOfWeek }).IsUnique();

            entity.HasOne(d => d.ClassSchedule).WithMany(p => p.Days)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<ClassTeacher>(entity =>
        {
            entity.HasOne(d => d.ClassSchedule).WithMany(p => p.ClassTeachers)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.User).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.AddedByUser).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.RemovedByUser).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.Property(e => e.IsAttended).HasDefaultValue(false);

            entity.HasOne(d => d.UserCompanyService).WithMany(p => p.UserSessions)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.MarkedByUser).WithMany()
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<SubscriptionCatalogItem>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Quantity).HasDefaultValue(1);
        });

        modelBuilder.Entity<SubscriptionBasePricing>(entity =>
        {
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<SubscriptionPackage>(entity =>
        {
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
        });

        modelBuilder.Entity<SubscriptionPackageItem>(entity =>
        {
            entity.HasOne(d => d.Package).WithMany(p => p.Items)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.CatalogItem).WithMany(p => p.PackageItems)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        modelBuilder.Entity<CompanySubscription>(entity =>
        {
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.Company).WithOne(p => p.CompanySubscription)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CompanyMembershipDeduction>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.HasIndex(e => new { e.CompanyId, e.DeductionDate })
                .HasDatabaseName("IX_CompanyMembershipDeduction_Company_Date");
        });

        modelBuilder.Entity<CompanySmsLog>(entity =>
        {
            entity.Property(e => e.SentAt).HasDefaultValueSql("(getdate())");
            entity.HasIndex(e => e.CompanyId).HasDatabaseName("IX_CompanySmsLog_Company");
        });

        modelBuilder.Entity<CompanySubscriptionPurchase>(entity =>
        {
            entity.Property(e => e.PurchasedAt).HasDefaultValueSql("(getdate())");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
