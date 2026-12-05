DECLARE @today date = '2026-12-05';
DECLARE @until date = '2026-12-19';

SELECT [m1].[LastName], [m1].[FirstName], [m1].[Phone], [m1].[Email], [m2].[Name] AS [Type], [m].[EndDate], [m2].[VisitsLimit], (
    SELECT COUNT(*)
    FROM [Bookings] AS [b]
    INNER JOIN [Schedule] AS [s] ON [b].[ScheduleId] = [s].[ScheduleId]
    WHERE [b].[MemberId] = [m].[MemberId] AND [b].[Status] <> 'Cancelled' AND CAST([s].[StartTime] AS date) >= [m].[StartDate] AND CAST([s].[StartTime] AS date) <= [m].[EndDate]) AS [Visits], CASE
    WHEN EXISTS (
        SELECT 1
        FROM [Memberships] AS [m3]
        WHERE [m3].[MemberId] = [m].[MemberId] AND [m3].[Status] = 'Active' AND [m3].[StartDate] > [m].[EndDate]) THEN CAST(1 AS bit)
    ELSE CAST(0 AS bit)
END AS [Renewed]
FROM [Memberships] AS [m]
INNER JOIN [Members] AS [m1] ON [m].[MemberId] = [m1].[MemberId]
INNER JOIN [MembershipTypes] AS [m2] ON [m].[TypeId] = [m2].[TypeId]
WHERE [m].[Status] = 'Active' AND [m].[EndDate] >= @today AND [m].[EndDate] <= @until AND NOT EXISTS (
    SELECT 1
    FROM [Memberships] AS [m0]
    WHERE [m0].[MemberId] = [m].[MemberId] AND [m0].[Status] = 'Active' AND [m0].[StartDate] > [m].[EndDate])
ORDER BY [m].[EndDate], [m1].[LastName]