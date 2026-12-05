DECLARE @day date = '2026-12-05';
DECLARE @f datetime2 = '2026-11-14T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-06T00:00:00.0000000';

SELECT [m].[LastName], [m].[FirstName], [m].[Phone], [m].[Email], [m].[RegistrationDate], (
    SELECT TOP(1) [m4].[Name]
    FROM [Memberships] AS [m2]
    INNER JOIN [MembershipTypes] AS [m4] ON [m2].[TypeId] = [m4].[TypeId]
    WHERE [m].[MemberId] = [m2].[MemberId] AND [m2].[Status] = 'Active' AND [m2].[StartDate] <= @day AND [m2].[EndDate] >= @day AND NOT EXISTS (
        SELECT 1
        FROM [MembershipFreezes] AS [m3]
        WHERE [m2].[MembershipId] = [m3].[MembershipId] AND [m3].[StartDate] <= @day AND [m3].[EndDate] >= @day)) AS [Type], (
    SELECT MAX([s0].[StartTime])
    FROM [Bookings] AS [b0]
    INNER JOIN [Schedule] AS [s0] ON [b0].[ScheduleId] = [s0].[ScheduleId]
    WHERE [m].[MemberId] = [b0].[MemberId] AND [b0].[Status] = 'Attended') AS [LastVisit]
FROM [Members] AS [m]
WHERE NOT EXISTS (
    SELECT 1
    FROM [Bookings] AS [b]
    INNER JOIN [Schedule] AS [s] ON [b].[ScheduleId] = [s].[ScheduleId]
    WHERE [b].[MemberId] = [m].[MemberId] AND [b].[Status] <> 'Cancelled' AND [s].[StartTime] >= @f AND [s].[StartTime] < @t) AND EXISTS (
    SELECT 1
    FROM [Memberships] AS [m0]
    WHERE [m].[MemberId] = [m0].[MemberId] AND [m0].[Status] = 'Active' AND [m0].[StartDate] <= @day AND [m0].[EndDate] >= @day AND NOT EXISTS (
        SELECT 1
        FROM [MembershipFreezes] AS [m1]
        WHERE [m0].[MembershipId] = [m1].[MembershipId] AND [m1].[StartDate] <= @day AND [m1].[EndDate] >= @day))
ORDER BY [m].[LastName], [m].[FirstName]