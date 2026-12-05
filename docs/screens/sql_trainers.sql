DECLARE @f datetime2 = '2026-11-01T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-06T00:00:00.0000000';

SELECT [v].[Trainer], COUNT(*) AS [Classes], COALESCE(SUM([v].[Booked]), 0) AS [Booked], COALESCE(SUM([v].[Attended]), 0) AS [Attended], COALESCE(SUM([v].[NoShow]), 0) AS [NoShow], AVG((100.0 * CAST([v].[Booked] AS decimal(18,2))) / CAST([v].[MaxParticipants] AS decimal(18,2))) AS [AvgFill]
FROM [vw_ScheduleDetails] AS [v]
WHERE [v].[StartTime] >= @f AND [v].[StartTime] < @t
GROUP BY [v].[TrainerId], [v].[Trainer]
ORDER BY COALESCE(SUM([v].[Booked]), 0) DESC, AVG((100.0 * CAST([v].[Booked] AS decimal(18,2))) / CAST([v].[MaxParticipants] AS decimal(18,2))) DESC