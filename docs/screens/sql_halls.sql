DECLARE @f datetime2 = '2026-11-07T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-05T00:00:00.0000000';

SELECT [v0].[Hall], [v0].[Day], COALESCE(SUM([v0].[DurationMin]), 0) AS [Minutes], COUNT(*) AS [Classes]
FROM (
    SELECT [v].[DurationMin], [v].[Hall], CONVERT(date, [v].[StartTime]) AS [Day]
    FROM [vw_ScheduleDetails] AS [v]
    WHERE [v].[StartTime] >= @f AND [v].[StartTime] < @t
) AS [v0]
GROUP BY [v0].[Hall], [v0].[Day]
ORDER BY [v0].[Hall]