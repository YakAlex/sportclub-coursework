DECLARE @p int = 15;
DECLARE @f datetime2 = '2026-11-05T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-13T00:00:00.0000000';

SELECT TOP(@p) [v].[StartTime], [v].[Activity], [v].[Trainer], [v].[Hall], [v].[Booked], [v].[MaxParticipants], ROUND((100.0 * CAST([v].[Booked] AS decimal(18,2))) / CAST([v].[MaxParticipants] AS decimal(18,2)), 1) AS [Fill]
FROM [vw_ScheduleDetails] AS [v]
WHERE [v].[StartTime] >= @f AND [v].[StartTime] < @t
ORDER BY ROUND((100.0 * CAST([v].[Booked] AS decimal(18,2))) / CAST([v].[MaxParticipants] AS decimal(18,2)), 1) DESC, [v].[StartTime]