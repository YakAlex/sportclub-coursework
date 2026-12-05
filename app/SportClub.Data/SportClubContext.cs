using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportClub.Data.Entities;

namespace SportClub.Data;

/// <summary>
/// Контекст EF Core для БД SportClubKR.
/// Підхід database-first: таблиці, обмеження, тригери й представлення створює SQL-скрипт
/// (db/01_create_db.sql, db/02_objects.sql), міграції не використовуються.
/// Fluent API нижче дзеркально описує схему: ключі, довжини й типи стовпців, унікальні індекси,
/// CHECK-обмеження, зв'язки та правила ON DELETE, тож модель EF відповідає фізичній БД.
/// </summary>
public class SportClubContext(DbContextOptions<SportClubContext> options) : DbContext(options)
{
    public DbSet<Hall> Halls => Set<Hall>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<MembershipFreeze> MembershipFreezes => Set<MembershipFreeze>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<ScheduleEntry> Schedule => Set<ScheduleEntry>();
    public DbSet<Booking> Bookings => Set<Booking>();

    // Представлення (лише читання)
    public DbSet<ScheduleDetailsView> ScheduleDetails => Set<ScheduleDetailsView>();
    public DbSet<MembershipBalanceView> MembershipBalances => Set<MembershipBalanceView>();
    public DbSet<TrainerStatsView> TrainerStats => Set<TrainerStatsView>();

    private const string PhoneCheck = "[{0}] LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'";
    private const string EmailCheck = "[Email] IS NULL OR ([Email] LIKE '%_@_%._%' AND [Email] NOT LIKE '% %')";

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.UseCollation("Ukrainian_100_CI_AS");

        mb.Entity<Hall>(e =>
        {
            e.ToTable("Halls", t =>
            {
                t.HasCheckConstraint("CK_Halls_Capacity", "[Capacity] BETWEEN 1 AND 200");
                t.HasCheckConstraint("CK_Halls_Area", "[AreaSqM] > 0 AND [AreaSqM] <= 5000");
            });
            e.HasKey(x => x.HallId).HasName("PK_Halls");
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.AreaSqM).HasPrecision(7, 2);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_Halls_Name");
        });

        mb.Entity<Trainer>(e =>
        {
            e.ToTable("Trainers", t =>
            {
                t.HasCheckConstraint("CK_Trainers_Salary", "[Salary] BETWEEN 8000 AND 200000");
                t.HasCheckConstraint("CK_Trainers_Phone", string.Format(PhoneCheck, "Phone"));
                t.HasCheckConstraint("CK_Trainers_Email", EmailCheck);
                t.HasCheckConstraint("CK_Trainers_HireDate", "[HireDate] >= '1990-01-01'");
            });
            e.HasKey(x => x.TrainerId).HasName("PK_Trainers");
            PersonName(e.Property(x => x.LastName), true);
            PersonName(e.Property(x => x.FirstName), true);
            PersonName(e.Property(x => x.MiddleName), false);
            e.Property(x => x.Phone).HasMaxLength(13).IsUnicode(false).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
            e.Property(x => x.Specialization).HasMaxLength(60).IsRequired();
            e.Property(x => x.HireDate).HasColumnType("date");
            e.Property(x => x.Salary).HasPrecision(9, 2);
            e.HasIndex(x => x.Phone).IsUnique().HasDatabaseName("UQ_Trainers_Phone");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Trainers_Email").HasFilter("[Email] IS NOT NULL");
        });

        mb.Entity<Member>(e =>
        {
            e.ToTable("Members", t =>
            {
                t.HasCheckConstraint("CK_Members_Gender", "[Gender] IN ('M', 'F')");
                t.HasCheckConstraint("CK_Members_Phone", string.Format(PhoneCheck, "Phone"));
                t.HasCheckConstraint("CK_Members_Email", EmailCheck);
                t.HasCheckConstraint("CK_Members_BirthDate", "[BirthDate] >= '1920-01-01'");
                t.HasCheckConstraint("CK_Members_Age", "DATEADD(YEAR, 14, [BirthDate]) <= [RegistrationDate]");
            });
            e.HasKey(x => x.MemberId).HasName("PK_Members");
            PersonName(e.Property(x => x.LastName), true);
            PersonName(e.Property(x => x.FirstName), true);
            PersonName(e.Property(x => x.MiddleName), false);
            e.Property(x => x.BirthDate).HasColumnType("date");
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(1).IsFixedLength().IsUnicode(false);
            e.Property(x => x.Phone).HasMaxLength(13).IsUnicode(false).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
            e.Property(x => x.RegistrationDate).HasColumnType("date");
            e.HasIndex(x => x.Phone).IsUnique().HasDatabaseName("UQ_Members_Phone");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Members_Email").HasFilter("[Email] IS NOT NULL");
            e.HasIndex(x => new { x.LastName, x.FirstName }).HasDatabaseName("IX_Members_Name");
        });

        mb.Entity<MembershipType>(e =>
        {
            e.ToTable("MembershipTypes", t =>
            {
                t.HasCheckConstraint("CK_MembershipTypes_Duration", "[DurationDays] BETWEEN 1 AND 730");
                t.HasCheckConstraint("CK_MembershipTypes_Visits", "[VisitsLimit] IS NULL OR [VisitsLimit] BETWEEN 1 AND 500");
                t.HasCheckConstraint("CK_MembershipTypes_Price", "[Price] BETWEEN 0 AND 100000");
            });
            e.HasKey(x => x.TypeId).HasName("PK_MembershipTypes");
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Price).HasPrecision(9, 2);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_MembershipTypes_Name");
        });

        mb.Entity<Membership>(e =>
        {
            e.ToTable("Memberships", t =>
            {
                t.HasCheckConstraint("CK_Memberships_Price", "[Price] BETWEEN 0 AND 100000");
                t.HasCheckConstraint("CK_Memberships_Status", "[Status] IN ('Active', 'Cancelled')");
                t.HasCheckConstraint("CK_Memberships_Dates", "[EndDate] > [StartDate] AND DATEDIFF(DAY, [StartDate], [EndDate]) <= 800");
            });
            e.HasKey(x => x.MembershipId).HasName("PK_Memberships");
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.EndDate).HasColumnType("date");
            e.Property(x => x.Price).HasPrecision(9, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
            e.HasIndex(x => new { x.MemberId, x.StartDate }).IsUnique().HasDatabaseName("UQ_Memberships_Member_Start");
            e.HasIndex(x => x.TypeId).HasDatabaseName("IX_Memberships_TypeId");
            e.HasIndex(x => x.EndDate).HasDatabaseName("IX_Memberships_EndDate");
            e.HasOne(x => x.Member).WithMany(m => m.Memberships).HasForeignKey(x => x.MemberId)
                .HasConstraintName("FK_Memberships_Members").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Type).WithMany(t => t.Memberships).HasForeignKey(x => x.TypeId)
                .HasConstraintName("FK_Memberships_MembershipTypes").OnDelete(DeleteBehavior.NoAction);
        });

        mb.Entity<MembershipFreeze>(e =>
        {
            e.ToTable("MembershipFreezes", t =>
            {
                t.HasCheckConstraint("CK_MembershipFreezes_Dates", "[EndDate] >= [StartDate]");
                t.HasCheckConstraint("CK_MembershipFreezes_Length", "DATEDIFF(DAY, [StartDate], [EndDate]) < 30");
                // Таблиця має тригер: EF Core не використовуватиме OUTPUT без INTO, несумісний з тригерами
                t.HasTrigger("TR_MembershipFreezes_Validate");
            });
            e.HasKey(x => x.FreezeId).HasName("PK_MembershipFreezes");
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.EndDate).HasColumnType("date");
            e.Property(x => x.Reason).HasMaxLength(200);
            e.HasIndex(x => x.MembershipId).HasDatabaseName("IX_MembershipFreezes_MembershipId");
            e.HasOne(x => x.Membership).WithMany(m => m.Freezes).HasForeignKey(x => x.MembershipId)
                .HasConstraintName("FK_MembershipFreezes_Memberships").OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Payment>(e =>
        {
            e.ToTable("Payments", t =>
            {
                t.HasCheckConstraint("CK_Payments_Amount", "[Amount] > 0 AND [Amount] <= 100000");
                t.HasCheckConstraint("CK_Payments_Method", "[Method] IN ('Cash', 'Card', 'Online')");
            });
            e.HasKey(x => x.PaymentId).HasName("PK_Payments");
            e.Property(x => x.Amount).HasPrecision(9, 2);
            e.Property(x => x.PaymentDate).HasColumnType("datetime2(0)");
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(10).IsUnicode(false);
            e.HasIndex(x => x.MembershipId).HasDatabaseName("IX_Payments_MembershipId");
            e.HasIndex(x => x.PaymentDate).HasDatabaseName("IX_Payments_PaymentDate");
            e.HasOne(x => x.Membership).WithMany(m => m.Payments).HasForeignKey(x => x.MembershipId)
                .HasConstraintName("FK_Payments_Memberships").OnDelete(DeleteBehavior.NoAction);
        });

        mb.Entity<Activity>(e =>
        {
            e.ToTable("Activities", t =>
                t.HasCheckConstraint("CK_Activities_Level", "[Level] IN ('Beginner', 'Intermediate', 'Advanced', 'All')"));
            e.HasKey(x => x.ActivityId).HasName("PK_Activities");
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Level).HasConversion<string>().HasMaxLength(12).IsUnicode(false);
            e.Property(x => x.Description).HasMaxLength(300);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("UQ_Activities_Name");
        });

        mb.Entity<ScheduleEntry>(e =>
        {
            e.ToTable("Schedule", t =>
            {
                t.HasCheckConstraint("CK_Schedule_Duration", "[DurationMin] BETWEEN 30 AND 180");
                t.HasCheckConstraint("CK_Schedule_MaxParticipants", "[MaxParticipants] BETWEEN 1 AND 200");
                t.HasCheckConstraint("CK_Schedule_StartTime", "CAST([StartTime] AS TIME(0)) BETWEEN '06:00' AND '22:00'");
                t.HasTrigger("TR_Schedule_Validate");
            });
            e.HasKey(x => x.ScheduleId).HasName("PK_Schedule");
            e.Ignore(x => x.EndTime);
            e.Property(x => x.StartTime).HasColumnType("datetime2(0)");
            e.HasIndex(x => new { x.HallId, x.StartTime }).IsUnique().HasDatabaseName("UQ_Schedule_Hall_Time");
            e.HasIndex(x => new { x.TrainerId, x.StartTime }).IsUnique().HasDatabaseName("UQ_Schedule_Trainer_Time");
            e.HasIndex(x => x.ActivityId).HasDatabaseName("IX_Schedule_ActivityId");
            e.HasIndex(x => x.StartTime).HasDatabaseName("IX_Schedule_StartTime");
            e.HasOne(x => x.Activity).WithMany(a => a.Classes).HasForeignKey(x => x.ActivityId)
                .HasConstraintName("FK_Schedule_Activities").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Trainer).WithMany(t => t.Classes).HasForeignKey(x => x.TrainerId)
                .HasConstraintName("FK_Schedule_Trainers").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Hall).WithMany(h => h.Classes).HasForeignKey(x => x.HallId)
                .HasConstraintName("FK_Schedule_Halls").OnDelete(DeleteBehavior.NoAction);
        });

        mb.Entity<Booking>(e =>
        {
            e.ToTable("Bookings", t =>
            {
                t.HasCheckConstraint("CK_Bookings_Status", "[Status] IN ('Booked', 'Attended', 'NoShow', 'Cancelled')");
                t.HasTrigger("TR_Bookings_Validate");
            });
            e.HasKey(x => x.BookingId).HasName("PK_Bookings");
            e.Property(x => x.BookedAt).HasColumnType("datetime2(0)");
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10).IsUnicode(false);
            e.HasIndex(x => new { x.ScheduleId, x.MemberId }).IsUnique().HasDatabaseName("UQ_Bookings_Schedule_Member");
            e.HasIndex(x => x.MemberId).HasDatabaseName("IX_Bookings_MemberId");
            e.HasOne(x => x.Schedule).WithMany(s => s.Bookings).HasForeignKey(x => x.ScheduleId)
                .HasConstraintName("FK_Bookings_Schedule").OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Member).WithMany(m => m.Bookings).HasForeignKey(x => x.MemberId)
                .HasConstraintName("FK_Bookings_Members").OnDelete(DeleteBehavior.NoAction);
        });

        // ---- представлення
        mb.Entity<ScheduleDetailsView>(e =>
        {
            e.HasNoKey().ToView("vw_ScheduleDetails");
            e.Property(x => x.Level).HasConversion<string>();
        });
        mb.Entity<MembershipBalanceView>(e =>
        {
            e.HasNoKey().ToView("vw_MembershipBalance");
            e.Property(x => x.Price).HasPrecision(9, 2);
            e.Property(x => x.Paid).HasPrecision(9, 2);
            e.Property(x => x.Debt).HasPrecision(9, 2);
        });
        mb.Entity<TrainerStatsView>(e =>
        {
            e.HasNoKey().ToView("vw_TrainerStats");
            e.Property(x => x.AvgFillPct).HasPrecision(5, 1);
            e.Property(x => x.AttendancePct).HasPrecision(5, 1);
        });
    }

    private static void PersonName<T>(PropertyBuilder<T> p, bool required) => p.HasMaxLength(50).IsRequired(required);
}
