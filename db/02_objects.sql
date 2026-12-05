-- =====================================================================
-- 02_objects.sql — серверна логіка БД SportClubKR:
-- функція, тригери (бізнес-правила, які не виразити через CHECK),
-- збережена процедура та представлення для звітів.
-- Скрипт ідемпотентний (CREATE OR ALTER).
-- =====================================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;   -- тригери й процедури зберігають цей параметр: потрібен для таблиць з фільтрованими індексами
GO
USE SportClubKR;
GO

-- ---------------------------------------------------------------------
-- fn_ActiveMembership — чинний абонемент клієнта на дату.
-- Абонемент чинний, якщо: не скасований, дата входить у [StartDate; EndDate]
-- і на цю дату абонемент не заморожений.
-- ---------------------------------------------------------------------
CREATE OR ALTER FUNCTION dbo.fn_ActiveMembership (@MemberId INT, @OnDate DATE)
RETURNS TABLE
AS RETURN
    SELECT TOP (1) m.MembershipId, m.StartDate, m.EndDate, t.VisitsLimit
    FROM dbo.Memberships m
    JOIN dbo.MembershipTypes t ON t.TypeId = m.TypeId
    WHERE m.MemberId = @MemberId
      AND m.Status = 'Active'
      AND @OnDate BETWEEN m.StartDate AND m.EndDate
      AND NOT EXISTS (SELECT 1 FROM dbo.MembershipFreezes f
                      WHERE f.MembershipId = m.MembershipId
                        AND @OnDate BETWEEN f.StartDate AND f.EndDate)
    ORDER BY m.StartDate DESC;
GO

-- ---------------------------------------------------------------------
-- TR_Schedule_Validate — правила для розкладу:
--  50001 ліміт учасників не може перевищувати місткість залу;
--  50002 заняття в залі не можуть перетинатися в часі;
--  50003 тренер не може вести заняття, що перетинаються в часі;
--  50004 ліміт учасників не можна зменшити нижче кількості записаних.
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER dbo.TR_Schedule_Validate
ON dbo.Schedule
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Halls h ON h.HallId = i.HallId
               WHERE i.MaxParticipants > h.Capacity)
        THROW 50001, N'Ліміт учасників заняття перевищує місткість залу.', 1;

    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.Schedule s ON s.HallId = i.HallId AND s.ScheduleId <> i.ScheduleId
               WHERE s.StartTime < DATEADD(MINUTE, i.DurationMin, i.StartTime)
                 AND i.StartTime < DATEADD(MINUTE, s.DurationMin, s.StartTime))
        THROW 50002, N'Зал у цей час зайнятий іншим заняттям.', 1;

    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.Schedule s ON s.TrainerId = i.TrainerId AND s.ScheduleId <> i.ScheduleId
               WHERE s.StartTime < DATEADD(MINUTE, i.DurationMin, i.StartTime)
                 AND i.StartTime < DATEADD(MINUTE, s.DurationMin, s.StartTime))
        THROW 50003, N'Тренер у цей час веде інше заняття.', 1;

    IF EXISTS (SELECT 1 FROM inserted i
               WHERE i.MaxParticipants < (SELECT COUNT(*) FROM dbo.Bookings b
                                          WHERE b.ScheduleId = i.ScheduleId AND b.Status <> 'Cancelled'))
        THROW 50004, N'Ліміт учасників не може бути меншим за кількість уже записаних клієнтів.', 1;
END;
GO

-- ---------------------------------------------------------------------
-- TR_Bookings_Validate — правила бронювання:
--  50011 на заняття не можна записати більше клієнтів, ніж MaxParticipants;
--  50012 клієнт повинен мати чинний (не скасований, не заморожений) абонемент на дату заняття;
--  50013 не можна перевищити ліміт відвідувань абонемента (VisitsLimit).
-- Правила 50012/50013 перевіряються лише для нових або «відновлених» записів
-- (зміна статусу на Attended/NoShow історичних записів їх не зачіпає).
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER dbo.TR_Bookings_Validate
ON dbo.Bookings
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    -- 1. Вільні місця
    IF EXISTS (
        SELECT 1
        FROM (SELECT DISTINCT ScheduleId FROM inserted WHERE Status <> 'Cancelled') x
        JOIN dbo.Schedule s ON s.ScheduleId = x.ScheduleId
        WHERE (SELECT COUNT(*) FROM dbo.Bookings b
               WHERE b.ScheduleId = x.ScheduleId AND b.Status <> 'Cancelled') > s.MaxParticipants)
        THROW 50011, N'На заняття немає вільних місць.', 1;

    -- Нові активні записи: вставлені або змінені клієнт/заняття або відновлені зі статусу Cancelled
    DECLARE @new TABLE (BookingId INT, MemberId INT, ClassDate DATE);
    INSERT INTO @new (BookingId, MemberId, ClassDate)
    SELECT i.BookingId, i.MemberId, CAST(s.StartTime AS DATE)
    FROM inserted i
    JOIN dbo.Schedule s ON s.ScheduleId = i.ScheduleId
    LEFT JOIN deleted d ON d.BookingId = i.BookingId
    WHERE i.Status <> 'Cancelled'
      AND (d.BookingId IS NULL OR d.MemberId <> i.MemberId OR d.ScheduleId <> i.ScheduleId OR d.Status = 'Cancelled');

    IF NOT EXISTS (SELECT 1 FROM @new) RETURN;

    -- 2. Чинний абонемент на дату заняття
    IF EXISTS (SELECT 1 FROM @new n
               WHERE NOT EXISTS (SELECT 1 FROM dbo.fn_ActiveMembership(n.MemberId, n.ClassDate)))
        THROW 50012, N'Клієнт не має чинного абонемента на дату заняття (абонемент відсутній, скасований, прострочений або заморожений).', 1;

    -- 3. Ліміт відвідувань абонемента
    IF EXISTS (
        SELECT 1
        FROM @new n
        CROSS APPLY dbo.fn_ActiveMembership(n.MemberId, n.ClassDate) a
        WHERE a.VisitsLimit IS NOT NULL
          AND (SELECT COUNT(*)
               FROM dbo.Bookings b
               JOIN dbo.Schedule s ON s.ScheduleId = b.ScheduleId
               WHERE b.MemberId = n.MemberId
                 AND b.Status <> 'Cancelled'
                 AND CAST(s.StartTime AS DATE) BETWEEN a.StartDate AND a.EndDate) > a.VisitsLimit)
        THROW 50013, N'Вичерпано ліміт відвідувань за абонементом.', 1;
END;
GO

-- ---------------------------------------------------------------------
-- TR_MembershipFreezes_Validate — правила заморожування:
--  50021 період заморожування має бути в межах дії абонемента;
--  50022 періоди заморожування одного абонемента не можуть перетинатися;
--  50023 сумарно абонемент можна заморозити не більше ніж на 30 днів;
--  50024 скасований абонемент заморозити не можна.
-- ---------------------------------------------------------------------
CREATE OR ALTER TRIGGER dbo.TR_MembershipFreezes_Validate
ON dbo.MembershipFreezes
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) RETURN;

    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Memberships m ON m.MembershipId = i.MembershipId
               WHERE m.Status = 'Cancelled')
        THROW 50024, N'Скасований абонемент заморозити не можна.', 1;

    IF EXISTS (SELECT 1 FROM inserted i JOIN dbo.Memberships m ON m.MembershipId = i.MembershipId
               WHERE i.StartDate < m.StartDate OR i.EndDate > m.EndDate)
        THROW 50021, N'Період заморожування має бути в межах дії абонемента.', 1;

    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.MembershipFreezes f ON f.MembershipId = i.MembershipId AND f.FreezeId <> i.FreezeId
               WHERE f.StartDate <= i.EndDate AND i.StartDate <= f.EndDate)
        THROW 50022, N'Періоди заморожування абонемента перетинаються.', 1;

    IF EXISTS (SELECT 1
               FROM dbo.MembershipFreezes f
               WHERE f.MembershipId IN (SELECT MembershipId FROM inserted)
               GROUP BY f.MembershipId
               HAVING SUM(DATEDIFF(DAY, f.StartDate, f.EndDate) + 1) > 30)
        THROW 50023, N'Сумарний термін заморожування абонемента перевищує 30 днів.', 1;
END;
GO

-- ---------------------------------------------------------------------
-- usp_FreezeMembership — бізнес-операція «Заморозити абонемент»:
-- в одній транзакції додає період заморожування і продовжує дію
-- абонемента на кількість днів заморожування.
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.usp_FreezeMembership
    @MembershipId INT,
    @StartDate    DATE,
    @EndDate      DATE,
    @Reason       NVARCHAR(200) = NULL,
    @FreezeId     INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;   -- будь-яка помилка відкочує всю транзакцію

    IF NOT EXISTS (SELECT 1 FROM dbo.Memberships WHERE MembershipId = @MembershipId)
        THROW 50031, N'Абонемент не знайдено.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Bookings b
               JOIN dbo.Schedule s ON s.ScheduleId = b.ScheduleId
               JOIN dbo.Memberships m ON m.MemberId = b.MemberId AND m.MembershipId = @MembershipId
               WHERE b.Status <> 'Cancelled'
                 AND CAST(s.StartTime AS DATE) BETWEEN @StartDate AND @EndDate)
        THROW 50032, N'На період заморожування в клієнта є записи на заняття — спершу скасуйте їх.', 1;

    BEGIN TRANSACTION;
        INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate, Reason)
        VALUES (@MembershipId, @StartDate, @EndDate, @Reason);
        SET @FreezeId = SCOPE_IDENTITY();

        UPDATE dbo.Memberships
        SET EndDate = DATEADD(DAY, DATEDIFF(DAY, @StartDate, @EndDate) + 1, EndDate)
        WHERE MembershipId = @MembershipId;
    COMMIT TRANSACTION;
END;
GO

-- ---------------------------------------------------------------------
-- vw_ScheduleDetails — розклад з назвами пов'язаних сутностей і заповненістю
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW dbo.vw_ScheduleDetails
AS
SELECT s.ScheduleId,
       s.ActivityId, s.TrainerId, s.HallId,
       s.StartTime,
       DATEADD(MINUTE, s.DurationMin, s.StartTime)         AS EndTime,
       a.Name                                               AS Activity,
       a.Level,
       t.LastName + N' ' + t.FirstName                      AS Trainer,
       h.Name                                               AS Hall,
       s.DurationMin,
       s.MaxParticipants,
       ISNULL(b.Booked, 0)                                  AS Booked,
       s.MaxParticipants - ISNULL(b.Booked, 0)              AS FreePlaces,
       ISNULL(b.Attended, 0)                                AS Attended,
       ISNULL(b.NoShow, 0)                                  AS NoShow
FROM dbo.Schedule s
JOIN dbo.Activities a ON a.ActivityId = s.ActivityId
JOIN dbo.Trainers   t ON t.TrainerId  = s.TrainerId
JOIN dbo.Halls      h ON h.HallId     = s.HallId
LEFT JOIN (SELECT ScheduleId,
                  SUM(CASE WHEN Status <> 'Cancelled' THEN 1 ELSE 0 END) AS Booked,
                  SUM(CASE WHEN Status = 'Attended'   THEN 1 ELSE 0 END) AS Attended,
                  SUM(CASE WHEN Status = 'NoShow'     THEN 1 ELSE 0 END) AS NoShow
           FROM dbo.Bookings GROUP BY ScheduleId) b ON b.ScheduleId = s.ScheduleId;
GO

-- ---------------------------------------------------------------------
-- vw_MembershipBalance — стан абонементів: оплачено, борг, заморожування,
-- використані відвідування та обчислюваний стан на поточну дату
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW dbo.vw_MembershipBalance
AS
SELECT m.MembershipId,
       m.MemberId,
       mb.LastName + N' ' + mb.FirstName                     AS Member,
       mb.Phone,
       t.Name                                                AS TypeName,
       m.StartDate,
       m.EndDate,
       m.Price,
       ISNULL(p.Paid, 0)                                     AS Paid,
       m.Price - ISNULL(p.Paid, 0)                           AS Debt,
       ISNULL(f.FreezeDays, 0)                               AS FreezeDays,
       t.VisitsLimit,
       ISNULL(v.Visits, 0)                                   AS VisitsUsed,
       CASE
           WHEN m.Status = 'Cancelled'                          THEN N'Скасований'
           WHEN CAST(GETDATE() AS DATE) < m.StartDate           THEN N'Очікує початку'
           WHEN CAST(GETDATE() AS DATE) > m.EndDate             THEN N'Завершений'
           WHEN f.FrozenToday = 1                               THEN N'Заморожений'
           ELSE N'Активний'
       END                                                   AS State
FROM dbo.Memberships m
JOIN dbo.Members mb        ON mb.MemberId = m.MemberId
JOIN dbo.MembershipTypes t ON t.TypeId    = m.TypeId
OUTER APPLY (SELECT SUM(Amount) AS Paid FROM dbo.Payments WHERE MembershipId = m.MembershipId) p
OUTER APPLY (SELECT SUM(DATEDIFF(DAY, StartDate, EndDate) + 1) AS FreezeDays,
                    MAX(CASE WHEN CAST(GETDATE() AS DATE) BETWEEN StartDate AND EndDate THEN 1 ELSE 0 END) AS FrozenToday
             FROM dbo.MembershipFreezes WHERE MembershipId = m.MembershipId) f
OUTER APPLY (SELECT COUNT(*) AS Visits
             FROM dbo.Bookings b JOIN dbo.Schedule s ON s.ScheduleId = b.ScheduleId
             WHERE b.MemberId = m.MemberId AND b.Status <> 'Cancelled'   -- як у ліміті тригера 50013
               AND CAST(s.StartTime AS DATE) BETWEEN m.StartDate AND m.EndDate) v;
GO

-- ---------------------------------------------------------------------
-- vw_TrainerStats — показники роботи тренерів
-- ---------------------------------------------------------------------
CREATE OR ALTER VIEW dbo.vw_TrainerStats
AS
SELECT t.TrainerId,
       t.LastName + N' ' + t.FirstName                         AS Trainer,
       t.Specialization,
       COUNT(d.ScheduleId)                                      AS Classes,
       ISNULL(SUM(d.Booked), 0)                                 AS Bookings,
       ISNULL(SUM(d.Attended), 0)                               AS Attended,
       CAST(ISNULL(AVG(100.0 * d.Booked / d.MaxParticipants), 0) AS DECIMAL(5,1)) AS AvgFillPct,
       CAST(CASE WHEN SUM(d.Attended + d.NoShow) > 0
                 THEN 100.0 * SUM(d.Attended) / SUM(d.Attended + d.NoShow) ELSE 0 END AS DECIMAL(5,1)) AS AttendancePct
FROM dbo.Trainers t
LEFT JOIN dbo.vw_ScheduleDetails d ON d.TrainerId = t.TrainerId
GROUP BY t.TrainerId, t.LastName, t.FirstName, t.Specialization;
GO

PRINT N'Серверні об''єкти створено: 1 функція, 3 тригери, 1 процедура, 3 представлення.';
GO
