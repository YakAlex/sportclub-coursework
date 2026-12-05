DECLARE @f datetime2 = '2026-07-01T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-06T00:00:00.0000000';

SELECT [s].[Year], [s].[Month], [s].[Name] AS [Type], COALESCE(SUM([s].[Amount]), 0.0) AS [Sum], COUNT(*) AS [Count]
FROM (
    SELECT [p].[Amount], [m0].[Name], DATEPART(year, [p].[PaymentDate]) AS [Year], DATEPART(month, [p].[PaymentDate]) AS [Month]
    FROM [Payments] AS [p]
    INNER JOIN [Memberships] AS [m] ON [p].[MembershipId] = [m].[MembershipId]
    INNER JOIN [MembershipTypes] AS [m0] ON [m].[TypeId] = [m0].[TypeId]
    WHERE [p].[PaymentDate] >= @f AND [p].[PaymentDate] < @t
) AS [s]
GROUP BY [s].[Year], [s].[Month], [s].[Name]
ORDER BY [s].[Year], [s].[Month]