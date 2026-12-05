DECLARE @f datetime2 = '2026-11-01T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-05T11:00:00.0000000';

SELECT [v].[Activity], [v].[Level], COUNT(*) AS [Classes], COALESCE(SUM([v].[Booked]), 0) AS [Booked], COALESCE(SUM([v].[Attended]), 0) AS [Attended], COALESCE(SUM([v].[NoShow]), 0) AS [NoShow]
FROM [vw_ScheduleDetails] AS [v]
WHERE [v].[StartTime] >= @f AND [v].[StartTime] < @t
GROUP BY [v].[Activity], [v].[Level]
ORDER BY COALESCE(SUM([v].[Attended]), 0) DESC