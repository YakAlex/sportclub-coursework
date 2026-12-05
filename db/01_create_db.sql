-- =====================================================================
-- Курсова робота з дисципліни «Технології проектування та
-- адміністрування баз даних та сховищ даних»
-- Тема: БД та інформаційна система «Спортивний клуб» (варіант 7)
-- Виконав: Якименко Олександр Олегович, група ТЦР-31
-- СУБД: Microsoft SQL Server 2022 Express
--
-- 01_create_db.sql — створення бази даних SportClubKR: таблиці,
-- первинні та зовнішні ключі, обмеження UNIQUE / CHECK / DEFAULT, індекси.
-- Скрипт ідемпотентний: наявна БД видаляється й створюється заново.
-- =====================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;   -- обов'язково для фільтрованих індексів
GO
USE master;
GO

IF DB_ID(N'SportClubKR') IS NOT NULL
BEGIN
    ALTER DATABASE SportClubKR SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SportClubKR;
END
GO

-- Українське порівняння (collation): правильне сортування літер і, ї, є, ґ
CREATE DATABASE SportClubKR COLLATE Ukrainian_100_CI_AS;
GO

-- На SQL Server Express нові БД за замовчуванням мають AUTO_CLOSE = ON:
-- після кожного відключення БД закривається, і перший запит виконується повільно.
-- Для робочої БД застосунку цей режим вимикаємо.
ALTER DATABASE SportClubKR SET AUTO_CLOSE OFF;
ALTER DATABASE SportClubKR SET RECOVERY SIMPLE;   -- навчальна БД; у реальній експлуатації — FULL + резервні копії журналу
GO

USE SportClubKR;
GO

-- ---------------------------------------------------------------------
-- 1. Halls — зали клубу
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Halls (
    HallId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Halls PRIMARY KEY,
    Name        NVARCHAR(60)      NOT NULL CONSTRAINT UQ_Halls_Name UNIQUE,
    Capacity    INT               NOT NULL CONSTRAINT CK_Halls_Capacity CHECK (Capacity BETWEEN 1 AND 200),
    AreaSqM     DECIMAL(7,2)      NOT NULL CONSTRAINT CK_Halls_Area CHECK (AreaSqM > 0 AND AreaSqM <= 5000)
);
GO

-- ---------------------------------------------------------------------
-- 2. Trainers — тренери
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Trainers (
    TrainerId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Trainers PRIMARY KEY,
    LastName        NVARCHAR(50)      NOT NULL,
    FirstName       NVARCHAR(50)      NOT NULL,
    MiddleName      NVARCHAR(50)      NULL,
    Phone           VARCHAR(13)       NOT NULL CONSTRAINT UQ_Trainers_Phone UNIQUE,
    Email           VARCHAR(100)      NULL,
    Specialization  NVARCHAR(60)      NOT NULL,
    HireDate        DATE              NOT NULL CONSTRAINT DF_Trainers_HireDate DEFAULT (CAST(GETDATE() AS DATE)),
    Salary          DECIMAL(9,2)      NOT NULL CONSTRAINT CK_Trainers_Salary CHECK (Salary BETWEEN 8000 AND 200000),
    IsActive        BIT               NOT NULL CONSTRAINT DF_Trainers_IsActive DEFAULT (1),
    CONSTRAINT CK_Trainers_Phone    CHECK (Phone LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'),
    CONSTRAINT CK_Trainers_Email    CHECK (Email IS NULL OR (Email LIKE '%_@_%._%' AND Email NOT LIKE '% %')),
    CONSTRAINT CK_Trainers_HireDate CHECK (HireDate >= '1990-01-01')
);
GO
-- UNIQUE для стовпця, що допускає NULL: звичайне обмеження UNIQUE у SQL Server
-- дозволяє лише один NULL, тому використовуємо фільтрований унікальний індекс.
CREATE UNIQUE INDEX UQ_Trainers_Email ON dbo.Trainers(Email) WHERE Email IS NOT NULL;
GO

-- ---------------------------------------------------------------------
-- 3. Members — клієнти (члени клубу)
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Members (
    MemberId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Members PRIMARY KEY,
    LastName          NVARCHAR(50)      NOT NULL,
    FirstName         NVARCHAR(50)      NOT NULL,
    MiddleName        NVARCHAR(50)      NULL,
    BirthDate         DATE              NOT NULL,
    Gender            CHAR(1)           NOT NULL CONSTRAINT CK_Members_Gender CHECK (Gender IN ('M', 'F')),
    Phone             VARCHAR(13)       NOT NULL CONSTRAINT UQ_Members_Phone UNIQUE,
    Email             VARCHAR(100)      NULL,
    RegistrationDate  DATE              NOT NULL CONSTRAINT DF_Members_RegDate DEFAULT (CAST(GETDATE() AS DATE)),
    CONSTRAINT CK_Members_Phone     CHECK (Phone LIKE '+380[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'),
    CONSTRAINT CK_Members_Email     CHECK (Email IS NULL OR (Email LIKE '%_@_%._%' AND Email NOT LIKE '% %')),
    CONSTRAINT CK_Members_BirthDate CHECK (BirthDate >= '1920-01-01'),
    -- клієнт має бути не молодшим за 14 років на дату реєстрації
    CONSTRAINT CK_Members_Age       CHECK (DATEADD(YEAR, 14, BirthDate) <= RegistrationDate)
);
GO
CREATE UNIQUE INDEX UQ_Members_Email ON dbo.Members(Email) WHERE Email IS NOT NULL;
CREATE INDEX IX_Members_Name ON dbo.Members(LastName, FirstName);
GO

-- ---------------------------------------------------------------------
-- 4. MembershipTypes — типи абонементів (тарифи)
-- ---------------------------------------------------------------------
CREATE TABLE dbo.MembershipTypes (
    TypeId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MembershipTypes PRIMARY KEY,
    Name          NVARCHAR(60)      NOT NULL CONSTRAINT UQ_MembershipTypes_Name UNIQUE,
    DurationDays  INT               NOT NULL CONSTRAINT CK_MembershipTypes_Duration CHECK (DurationDays BETWEEN 1 AND 730),
    VisitsLimit   INT               NULL     CONSTRAINT CK_MembershipTypes_Visits CHECK (VisitsLimit IS NULL OR VisitsLimit BETWEEN 1 AND 500),
    Price         DECIMAL(9,2)      NOT NULL CONSTRAINT CK_MembershipTypes_Price CHECK (Price BETWEEN 0 AND 100000),
    IsActive      BIT               NOT NULL CONSTRAINT DF_MembershipTypes_IsActive DEFAULT (1)
);
GO

-- ---------------------------------------------------------------------
-- 5. Memberships — абонементи, продані клієнтам
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Memberships (
    MembershipId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Memberships PRIMARY KEY,
    MemberId      INT               NOT NULL CONSTRAINT FK_Memberships_Members
                                    REFERENCES dbo.Members(MemberId) ON DELETE NO ACTION,
    TypeId        INT               NOT NULL CONSTRAINT FK_Memberships_MembershipTypes
                                    REFERENCES dbo.MembershipTypes(TypeId) ON DELETE NO ACTION,
    StartDate     DATE              NOT NULL,
    EndDate       DATE              NOT NULL,
    -- ціна на момент продажу (тариф може змінитися пізніше — історія продажів не змінюється)
    Price         DECIMAL(9,2)      NOT NULL CONSTRAINT CK_Memberships_Price CHECK (Price BETWEEN 0 AND 100000),
    Status        VARCHAR(10)       NOT NULL CONSTRAINT DF_Memberships_Status DEFAULT ('Active')
                                    CONSTRAINT CK_Memberships_Status CHECK (Status IN ('Active', 'Cancelled')),
    CreatedAt     DATETIME2(0)      NOT NULL CONSTRAINT DF_Memberships_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Memberships_Dates  CHECK (EndDate > StartDate AND DATEDIFF(DAY, StartDate, EndDate) <= 800),
    CONSTRAINT UQ_Memberships_Member_Start UNIQUE (MemberId, StartDate)
);
GO
CREATE INDEX IX_Memberships_TypeId  ON dbo.Memberships(TypeId);
CREATE INDEX IX_Memberships_EndDate ON dbo.Memberships(EndDate) INCLUDE (MemberId, StartDate, Status);
GO

-- ---------------------------------------------------------------------
-- 6. MembershipFreezes — періоди заморожування абонементів
-- ---------------------------------------------------------------------
CREATE TABLE dbo.MembershipFreezes (
    FreezeId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MembershipFreezes PRIMARY KEY,
    MembershipId  INT               NOT NULL CONSTRAINT FK_MembershipFreezes_Memberships
                                    REFERENCES dbo.Memberships(MembershipId) ON DELETE CASCADE,
    StartDate     DATE              NOT NULL,
    EndDate       DATE              NOT NULL,
    Reason        NVARCHAR(200)     NULL,
    CONSTRAINT CK_MembershipFreezes_Dates  CHECK (EndDate >= StartDate),
    -- одне заморожування — не довше за 30 днів
    CONSTRAINT CK_MembershipFreezes_Length CHECK (DATEDIFF(DAY, StartDate, EndDate) < 30)
);
GO
CREATE INDEX IX_MembershipFreezes_MembershipId ON dbo.MembershipFreezes(MembershipId);
GO

-- ---------------------------------------------------------------------
-- 7. Payments — оплати абонементів (допускається оплата частинами)
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Payments (
    PaymentId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Payments PRIMARY KEY,
    MembershipId  INT               NOT NULL CONSTRAINT FK_Payments_Memberships
                                    REFERENCES dbo.Memberships(MembershipId) ON DELETE NO ACTION,
    Amount        DECIMAL(9,2)      NOT NULL CONSTRAINT CK_Payments_Amount CHECK (Amount > 0 AND Amount <= 100000),
    PaymentDate   DATETIME2(0)      NOT NULL CONSTRAINT DF_Payments_PaymentDate DEFAULT (SYSDATETIME()),
    Method        VARCHAR(10)       NOT NULL CONSTRAINT DF_Payments_Method DEFAULT ('Card')
                                    CONSTRAINT CK_Payments_Method CHECK (Method IN ('Cash', 'Card', 'Online'))
);
GO
CREATE INDEX IX_Payments_MembershipId ON dbo.Payments(MembershipId) INCLUDE (Amount);
CREATE INDEX IX_Payments_PaymentDate  ON dbo.Payments(PaymentDate) INCLUDE (Amount, Method);
GO

-- ---------------------------------------------------------------------
-- 8. Activities — види групових занять
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Activities (
    ActivityId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Activities PRIMARY KEY,
    Name         NVARCHAR(60)      NOT NULL CONSTRAINT UQ_Activities_Name UNIQUE,
    Level        VARCHAR(12)       NOT NULL CONSTRAINT DF_Activities_Level DEFAULT ('All')
                                   CONSTRAINT CK_Activities_Level CHECK (Level IN ('Beginner', 'Intermediate', 'Advanced', 'All')),
    Description  NVARCHAR(300)     NULL
);
GO

-- ---------------------------------------------------------------------
-- 9. Schedule — розклад групових занять
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Schedule (
    ScheduleId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Schedule PRIMARY KEY,
    ActivityId       INT               NOT NULL CONSTRAINT FK_Schedule_Activities REFERENCES dbo.Activities(ActivityId) ON DELETE NO ACTION,
    TrainerId        INT               NOT NULL CONSTRAINT FK_Schedule_Trainers   REFERENCES dbo.Trainers(TrainerId)     ON DELETE NO ACTION,
    HallId           INT               NOT NULL CONSTRAINT FK_Schedule_Halls      REFERENCES dbo.Halls(HallId)           ON DELETE NO ACTION,
    StartTime        DATETIME2(0)      NOT NULL,
    DurationMin      INT               NOT NULL CONSTRAINT CK_Schedule_Duration CHECK (DurationMin BETWEEN 30 AND 180),
    MaxParticipants  INT               NOT NULL CONSTRAINT CK_Schedule_MaxParticipants CHECK (MaxParticipants BETWEEN 1 AND 200),
    -- клуб працює з 06:00 до 23:00: заняття починається не раніше 06:00 і не пізніше 22:00
    CONSTRAINT CK_Schedule_StartTime CHECK (CAST(StartTime AS TIME(0)) BETWEEN '06:00' AND '22:00'),
    -- в одному залі в той самий час може початися лише одне заняття
    CONSTRAINT UQ_Schedule_Hall_Time    UNIQUE (HallId, StartTime),
    -- тренер не може почати два заняття одночасно
    CONSTRAINT UQ_Schedule_Trainer_Time UNIQUE (TrainerId, StartTime)
);
GO
CREATE INDEX IX_Schedule_ActivityId ON dbo.Schedule(ActivityId);
CREATE INDEX IX_Schedule_StartTime  ON dbo.Schedule(StartTime) INCLUDE (ActivityId, TrainerId, HallId, DurationMin, MaxParticipants);
GO

-- ---------------------------------------------------------------------
-- 10. Bookings — записи клієнтів на заняття та облік відвідувань
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Bookings (
    BookingId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Bookings PRIMARY KEY,
    ScheduleId  INT               NOT NULL CONSTRAINT FK_Bookings_Schedule
                                  REFERENCES dbo.Schedule(ScheduleId) ON DELETE CASCADE,
    MemberId    INT               NOT NULL CONSTRAINT FK_Bookings_Members
                                  REFERENCES dbo.Members(MemberId) ON DELETE NO ACTION,
    BookedAt    DATETIME2(0)      NOT NULL CONSTRAINT DF_Bookings_BookedAt DEFAULT (SYSDATETIME()),
    -- Booked — записаний; Attended — відвідав; NoShow — не прийшов; Cancelled — скасував запис
    Status      VARCHAR(10)       NOT NULL CONSTRAINT DF_Bookings_Status DEFAULT ('Booked')
                                  CONSTRAINT CK_Bookings_Status CHECK (Status IN ('Booked', 'Attended', 'NoShow', 'Cancelled')),
    -- клієнт не може двічі записатися на те саме заняття
    CONSTRAINT UQ_Bookings_Schedule_Member UNIQUE (ScheduleId, MemberId)
);
GO
CREATE INDEX IX_Bookings_MemberId ON dbo.Bookings(MemberId) INCLUDE (ScheduleId, Status);
GO

PRINT N'БД SportClubKR створено: 10 таблиць.';
GO
