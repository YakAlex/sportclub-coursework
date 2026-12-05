-- =====================================================================
-- 04_check_constraints.sql — перевірка обмежень цілісності та тригерів SportClubKR.
-- Кожна інструкція навмисно порушує одне обмеження й ОЧІКУВАНО завершується помилкою.
-- Кожна спроба виконується у власній транзакції з відкатом, тож дані БД не змінюються.
-- Результат: одна таблиця «обмеження — код помилки — повідомлення SQL Server».
-- (згенеровано db/gen/generate.py — ідентифікатори підібрано під тестові дані)
-- =====================================================================
SET QUOTED_IDENTIFIER ON;
GO
USE SportClubKR;
GO
SET NOCOUNT ON;
DECLARE @r TABLE (No INT IDENTITY(1,1), [Constraint] NVARCHAR(60), [Check] NVARCHAR(200), Result NVARCHAR(20), ErrNo INT, Message NVARCHAR(400));
DECLARE @x INT;

-- PK_Halls: Повторне значення первинного ключа HallId = 1
BEGIN TRY
    BEGIN TRANSACTION;
    SET IDENTITY_INSERT dbo.Halls ON; INSERT INTO dbo.Halls (HallId, Name, Capacity, AreaSqM) VALUES (1, N'Дубль', 10, 50);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'PK_Halls', N'Повторне значення первинного ключа HallId = 1', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'PK_Halls', N'Повторне значення первинного ключа HallId = 1', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;
SET IDENTITY_INSERT dbo.Halls OFF;

-- UQ_Halls_Name: Зал з назвою, що вже існує
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (N'Тренажерний зал', 10, 50);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Halls_Name', N'Зал з назвою, що вже існує', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Halls_Name', N'Зал з назвою, що вже існує', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Halls_Capacity: Місткість залу 0
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (N'Новий зал', 0, 50);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Halls_Capacity', N'Місткість залу 0', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Halls_Capacity', N'Місткість залу 0', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Halls_Area: Від'ємна площа залу
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (N'Новий зал', 10, -5);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Halls_Area', N'Від''ємна площа залу', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Halls_Area', N'Від''ємна площа залу', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- NOT NULL (Halls.Name): Зал без назви
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Halls (Name, Capacity, AreaSqM) VALUES (NULL, 10, 50);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'NOT NULL (Halls.Name)', N'Зал без назви', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'NOT NULL (Halls.Name)', N'Зал без назви', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Trainers_Phone: Тренер з телефоном, що вже є в БД
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380635881399', N'Йога', 20000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Trainers_Phone', N'Тренер з телефоном, що вже є в БД', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Trainers_Phone', N'Тренер з телефоном, що вже є в БД', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Trainers_Phone: Телефон не у форматі +380XXXXXXXXX
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '0671234567', N'Йога', 20000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Trainers_Phone', N'Телефон не у форматі +380XXXXXXXXX', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Trainers_Phone', N'Телефон не у форматі +380XXXXXXXXX', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Trainers_Email: E-mail без символу @
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Email, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', 'trainer.example.com', N'Йога', 20000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Trainers_Email', N'E-mail без символу @', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Trainers_Email', N'E-mail без символу @', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Trainers_Email: Повторний e-mail тренера (фільтрований унікальний індекс)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Email, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', 'a.kovalenko@example.org', N'Йога', 20000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Trainers_Email', N'Повторний e-mail тренера (фільтрований унікальний індекс)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Trainers_Email', N'Повторний e-mail тренера (фільтрований унікальний індекс)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Trainers_Salary: Зарплата нижче мінімальної (5000)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary) VALUES (N'Тест', N'Тест', '+380670000001', N'Йога', 5000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Trainers_Salary', N'Зарплата нижче мінімальної (5000)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Trainers_Salary', N'Зарплата нижче мінімальної (5000)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Trainers_HireDate: Дата прийому до 1990 року
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Trainers (LastName, FirstName, Phone, Specialization, Salary, HireDate) VALUES (N'Тест', N'Тест', '+380670000001', N'Йога', 20000, '1985-05-05');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Trainers_HireDate', N'Дата прийому до 1990 року', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Trainers_HireDate', N'Дата прийому до 1990 року', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- NOT NULL (Members.LastName): Клієнт без прізвища
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (NULL, N'Іван', '1990-01-01', 'M', '+380670000002');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'NOT NULL (Members.LastName)', N'Клієнт без прізвища', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'NOT NULL (Members.LastName)', N'Клієнт без прізвища', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Members_Gender: Стать «X»
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'X', '+380670000002');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Members_Gender', N'Стать «X»', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Members_Gender', N'Стать «X»', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Members_Age: Клієнтові 10 років на дату реєстрації
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone, RegistrationDate) VALUES (N'Тест', N'Малюк', '2016-03-01', 'M', '+380670000002', '2026-12-01');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Members_Age', N'Клієнтові 10 років на дату реєстрації', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Members_Age', N'Клієнтові 10 років на дату реєстрації', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Members_BirthDate: Дата народження 1900 рік
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1900-01-01', 'M', '+380670000002');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Members_BirthDate', N'Дата народження 1900 рік', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Members_BirthDate', N'Дата народження 1900 рік', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Members_Phone: Клієнт з телефоном, що вже є в БД
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '+380736073927');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Members_Phone', N'Клієнт з телефоном, що вже є в БД', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Members_Phone', N'Клієнт з телефоном, що вже є в БД', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Members_Email: Повторний e-mail клієнта
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone, Email) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '+380670000002', 'd.lukianenko@example.com');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Members_Email', N'Повторний e-mail клієнта', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Members_Email', N'Повторний e-mail клієнта', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Members_Phone: Телефон з літерами
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Members (LastName, FirstName, BirthDate, Gender, Phone) VALUES (N'Тест', N'Іван', '1990-01-01', 'M', '+38067ABC1234');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Members_Phone', N'Телефон з літерами', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Members_Phone', N'Телефон з літерами', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_MembershipTypes_Name: Тип абонемента з наявною назвою
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES (N'Місячний безлімітний', 30, 1000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_MembershipTypes_Name', N'Тип абонемента з наявною назвою', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_MembershipTypes_Name', N'Тип абонемента з наявною назвою', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_MembershipTypes_Duration: Тривалість 0 днів
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES (N'Тест', 0, 1000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_MembershipTypes_Duration', N'Тривалість 0 днів', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_MembershipTypes_Duration', N'Тривалість 0 днів', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_MembershipTypes_Visits: Ліміт відвідувань 0
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipTypes (Name, DurationDays, VisitsLimit, Price) VALUES (N'Тест', 30, 0, 1000);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_MembershipTypes_Visits', N'Ліміт відвідувань 0', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_MembershipTypes_Visits', N'Ліміт відвідувань 0', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_MembershipTypes_Price: Від'ємна ціна
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipTypes (Name, DurationDays, Price) VALUES (N'Тест', 30, -1);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_MembershipTypes_Price', N'Від''ємна ціна', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_MembershipTypes_Price', N'Від''ємна ціна', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Memberships_Members: Абонемент для неіснуючого клієнта 9999
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (9999, 3, '2026-12-10', '2027-01-08', 1400);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Memberships_Members', N'Абонемент для неіснуючого клієнта 9999', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Memberships_Members', N'Абонемент для неіснуючого клієнта 9999', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Memberships_MembershipTypes: Абонемент неіснуючого типу 99
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (13, 99, '2026-12-10', '2027-01-08', 1400);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Memberships_MembershipTypes', N'Абонемент неіснуючого типу 99', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Memberships_MembershipTypes', N'Абонемент неіснуючого типу 99', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Memberships_Dates: Дата закінчення раніше за дату початку
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (13, 3, '2026-12-10', '2026-12-01', 1400);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Memberships_Dates', N'Дата закінчення раніше за дату початку', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Memberships_Dates', N'Дата закінчення раніше за дату початку', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Memberships_Status: Недопустимий статус «Frozen»
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price, Status) VALUES (13, 3, '2026-12-10', '2027-01-08', 1400, 'Frozen');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Memberships_Status', N'Недопустимий статус «Frozen»', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Memberships_Status', N'Недопустимий статус «Frozen»', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Memberships_Price: Від'ємна ціна продажу
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (13, 3, '2026-12-10', '2027-01-08', -100);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Memberships_Price', N'Від''ємна ціна продажу', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Memberships_Price', N'Від''ємна ціна продажу', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Memberships_Member_Start: Другий абонемент клієнта з тією самою датою початку
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Memberships (MemberId, TypeId, StartDate, EndDate, Price) VALUES (27, 3, '2026-01-04', '2026-02-02', 1400);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Memberships_Member_Start', N'Другий абонемент клієнта з тією самою датою початку', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Memberships_Member_Start', N'Другий абонемент клієнта з тією самою датою початку', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Payments_Amount: Оплата на суму 0
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES (1, 0, 'Cash');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Payments_Amount', N'Оплата на суму 0', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Payments_Amount', N'Оплата на суму 0', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Payments_Method: Невідомий спосіб оплати «Bitcoin»
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES (1, 100, 'Bitcoin');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Payments_Method', N'Невідомий спосіб оплати «Bitcoin»', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Payments_Method', N'Невідомий спосіб оплати «Bitcoin»', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Payments_Memberships: Оплата неіснуючого абонемента 9999
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Payments (MembershipId, Amount, Method) VALUES (9999, 100, 'Cash');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Payments_Memberships', N'Оплата неіснуючого абонемента 9999', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Payments_Memberships', N'Оплата неіснуючого абонемента 9999', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_MembershipFreezes_Dates: Заморожування: кінець раніше за початок
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (1, '2026-12-20', '2026-12-10');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_MembershipFreezes_Dates', N'Заморожування: кінець раніше за початок', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_MembershipFreezes_Dates', N'Заморожування: кінець раніше за початок', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_MembershipFreezes_Length: Заморожування на 45 днів
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (1, '2026-12-10', '2027-01-23');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_MembershipFreezes_Length', N'Заморожування на 45 днів', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_MembershipFreezes_Length', N'Заморожування на 45 днів', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_MembershipFreezes_Memberships: Заморожування неіснуючого абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (9999, '2026-12-10', '2026-12-12');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_MembershipFreezes_Memberships', N'Заморожування неіснуючого абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_MembershipFreezes_Memberships', N'Заморожування неіснуючого абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Activities_Name: Вид заняття з наявною назвою
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Activities (Name, Level) VALUES (N'Хатха-йога', 'All');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Activities_Name', N'Вид заняття з наявною назвою', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Activities_Name', N'Вид заняття з наявною назвою', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Activities_Level: Недопустимий рівень «Expert»
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Activities (Name, Level) VALUES (N'Тест', 'Expert');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Activities_Level', N'Недопустимий рівень «Expert»', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Activities_Level', N'Недопустимий рівень «Expert»', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Schedule_Duration: Заняття тривалістю 15 хв
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 15:00', 15, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Schedule_Duration', N'Заняття тривалістю 15 хв', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Schedule_Duration', N'Заняття тривалістю 15 хв', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Schedule_MaxParticipants: Ліміт учасників 0
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 15:00', 60, 0);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Schedule_MaxParticipants', N'Ліміт учасників 0', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Schedule_MaxParticipants', N'Ліміт учасників 0', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Schedule_StartTime: Заняття о 23:30 (клуб зачинено)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 3, '2026-12-08 23:30', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Schedule_StartTime', N'Заняття о 23:30 (клуб зачинено)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Schedule_StartTime', N'Заняття о 23:30 (клуб зачинено)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Schedule_Hall_Time: Два заняття в одному залі в той самий час
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 5, '2026-12-07 19:30:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Schedule_Hall_Time', N'Два заняття в одному залі в той самий час', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Schedule_Hall_Time', N'Два заняття в одному залі в той самий час', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Schedule_Trainer_Time: Тренер веде два заняття в той самий час
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 6, 7, '2026-12-07 19:30:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Schedule_Trainer_Time', N'Тренер веде два заняття в той самий час', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Schedule_Trainer_Time', N'Тренер веде два заняття в той самий час', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Schedule_Halls: Заняття в неіснуючому залі 99
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 9, 99, '2026-12-08 15:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Schedule_Halls', N'Заняття в неіснуючому залі 99', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Schedule_Halls', N'Заняття в неіснуючому залі 99', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Schedule_Trainers: Заняття з неіснуючим тренером 99
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (1, 99, 3, '2026-12-08 15:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Schedule_Trainers', N'Заняття з неіснуючим тренером 99', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Schedule_Trainers', N'Заняття з неіснуючим тренером 99', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Schedule_Activities: Заняття неіснуючого виду 99
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (99, 9, 3, '2026-12-08 15:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Schedule_Activities', N'Заняття неіснуючого виду 99', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Schedule_Activities', N'Заняття неіснуючого виду 99', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- CK_Bookings_Status: Недопустимий статус бронювання «Maybe»
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId, Status) VALUES (118, 27, 'Maybe');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'CK_Bookings_Status', N'Недопустимий статус бронювання «Maybe»', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'CK_Bookings_Status', N'Недопустимий статус бронювання «Maybe»', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- UQ_Bookings_Schedule_Member: Повторний запис клієнта на те саме заняття
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (1, 44);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'UQ_Bookings_Schedule_Member', N'Повторний запис клієнта на те саме заняття', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'UQ_Bookings_Schedule_Member', N'Повторний запис клієнта на те саме заняття', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Bookings_Schedule: Запис на неіснуюче заняття
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (99999, 27);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Bookings_Schedule', N'Запис на неіснуюче заняття', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Bookings_Schedule', N'Запис на неіснуюче заняття', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Bookings_Members: Запис неіснуючого клієнта
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (118, 9999);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Bookings_Members', N'Запис неіснуючого клієнта', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Bookings_Members', N'Запис неіснуючого клієнта', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Schedule_Halls (DELETE): Видалення залу, у якому є заняття
BEGIN TRY
    BEGIN TRANSACTION;
    DELETE FROM dbo.Halls WHERE HallId = 1;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Schedule_Halls (DELETE)', N'Видалення залу, у якому є заняття', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Schedule_Halls (DELETE)', N'Видалення залу, у якому є заняття', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Memberships_Members (DELETE): Видалення клієнта, що має абонементи
BEGIN TRY
    BEGIN TRANSACTION;
    DELETE FROM dbo.Members WHERE MemberId = 27;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Memberships_Members (DELETE)', N'Видалення клієнта, що має абонементи', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Memberships_Members (DELETE)', N'Видалення клієнта, що має абонементи', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Memberships_MembershipTypes (DELETE): Видалення типу абонемента, який продавався
BEGIN TRY
    BEGIN TRANSACTION;
    DELETE FROM dbo.MembershipTypes WHERE TypeId = 7;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Memberships_MembershipTypes (DELETE)', N'Видалення типу абонемента, який продавався', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Memberships_MembershipTypes (DELETE)', N'Видалення типу абонемента, який продавався', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- FK_Payments_Memberships (DELETE): Видалення оплаченого абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    DELETE FROM dbo.Memberships WHERE MembershipId = 1;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'FK_Payments_Memberships (DELETE)', N'Видалення оплаченого абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'FK_Payments_Memberships (DELETE)', N'Видалення оплаченого абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Schedule_Validate (50001): Ліміт учасників більший за місткість залу
BEGIN TRY
    BEGIN TRANSACTION;
    UPDATE dbo.Schedule SET MaxParticipants = 100 WHERE ScheduleId = 118;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Schedule_Validate (50001)', N'Ліміт учасників більший за місткість залу', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Schedule_Validate (50001)', N'Ліміт учасників більший за місткість залу', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Schedule_Validate (50002): Заняття в залі перетинається з іншим (зсув на 30 хв)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (3, 9, 5, '2026-12-07 20:00:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Schedule_Validate (50002)', N'Заняття в залі перетинається з іншим (зсув на 30 хв)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Schedule_Validate (50002)', N'Заняття в залі перетинається з іншим (зсув на 30 хв)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Schedule_Validate (50003): Тренер має заняття, що перетинається (зсув на 20 хв)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Schedule (ActivityId, TrainerId, HallId, StartTime, DurationMin, MaxParticipants) VALUES (3, 6, 7, '2026-12-07 19:50:00', 60, 10);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Schedule_Validate (50003)', N'Тренер має заняття, що перетинається (зсув на 20 хв)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Schedule_Validate (50003)', N'Тренер має заняття, що перетинається (зсув на 20 хв)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Schedule_Validate (50004): Зменшення ліміту нижче кількості записаних (6)
BEGIN TRY
    BEGIN TRANSACTION;
    UPDATE dbo.Schedule SET MaxParticipants = 1 WHERE ScheduleId = 1;
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Schedule_Validate (50004)', N'Зменшення ліміту нижче кількості записаних (6)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Schedule_Validate (50004)', N'Зменшення ліміту нижче кількості записаних (6)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Bookings_Validate (50011): Запис на повністю заповнене заняття №127
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (127, 3);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Bookings_Validate (50011)', N'Запис на повністю заповнене заняття №127', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Bookings_Validate (50011)', N'Запис на повністю заповнене заняття №127', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Bookings_Validate (50012): Запис клієнта без абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (118, 13);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Bookings_Validate (50012)', N'Запис клієнта без абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Bookings_Validate (50012)', N'Запис клієнта без абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Bookings_Validate (50012): Запис клієнта із замороженим абонементом
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (118, 27);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Bookings_Validate (50012)', N'Запис клієнта із замороженим абонементом', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Bookings_Validate (50012)', N'Запис клієнта із замороженим абонементом', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_Bookings_Validate (50013): Запис понад ліміт відвідувань (12) абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Bookings (ScheduleId, MemberId) VALUES (4, 16);
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_Bookings_Validate (50013)', N'Запис понад ліміт відвідувань (12) абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_Bookings_Validate (50013)', N'Запис понад ліміт відвідувань (12) абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_MembershipFreezes_Validate (50021): Заморожування поза терміном дії абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (6, '2027-03-26', '2027-03-31');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_MembershipFreezes_Validate (50021)', N'Заморожування поза терміном дії абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_MembershipFreezes_Validate (50021)', N'Заморожування поза терміном дії абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_MembershipFreezes_Validate (50022): Заморожування перетинається з наявним
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (6, '2026-11-18', '2026-11-25');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_MembershipFreezes_Validate (50022)', N'Заморожування перетинається з наявним', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_MembershipFreezes_Validate (50022)', N'Заморожування перетинається з наявним', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_MembershipFreezes_Validate (50023): Сумарне заморожування понад 30 днів (7 + 28)
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (6, '2026-12-08', '2027-01-04');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_MembershipFreezes_Validate (50023)', N'Сумарне заморожування понад 30 днів (7 + 28)', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_MembershipFreezes_Validate (50023)', N'Сумарне заморожування понад 30 днів (7 + 28)', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- TR_MembershipFreezes_Validate (50024): Заморожування скасованого абонемента
BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.MembershipFreezes (MembershipId, StartDate, EndDate) VALUES (7, '2026-09-20', '2026-09-22');
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'TR_MembershipFreezes_Validate (50024)', N'Заморожування скасованого абонемента', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'TR_MembershipFreezes_Validate (50024)', N'Заморожування скасованого абонемента', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

-- usp_FreezeMembership (50032): Заморожування на період, коли клієнт записаний на заняття
BEGIN TRY
    BEGIN TRANSACTION;
    EXEC dbo.usp_FreezeMembership @MembershipId = 61, @StartDate = '2026-12-05', @EndDate = '2026-12-07';
    ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result) VALUES (N'usp_FreezeMembership (50032)', N'Заморожування на період, коли клієнт записаний на заняття', N'НЕ СПРАЦЮВАЛО');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    INSERT INTO @r ([Constraint], [Check], Result, ErrNo, Message) VALUES (N'usp_FreezeMembership (50032)', N'Заморожування на період, коли клієнт записаний на заняття', N'Відхилено', ERROR_NUMBER(), ERROR_MESSAGE());
END CATCH;

SELECT No AS [№], [Constraint] AS [Обмеження], [Check] AS [Перевірка], Result AS [Результат], ErrNo AS [Код], Message AS [Повідомлення SQL Server] FROM @r ORDER BY No;
SELECT COUNT(*) AS [Усього перевірок], SUM(CASE WHEN Result = N'Відхилено' THEN 1 ELSE 0 END) AS [Відхилено], SUM(CASE WHEN Result <> N'Відхилено' THEN 1 ELSE 0 END) AS [Не спрацювало] FROM @r;
GO
