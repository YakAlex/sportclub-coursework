DECLARE @minDebt decimal(9,2) = 1.0;

SELECT [m0].[LastName], [m0].[FirstName], [m0].[Phone], [m1].[Name] AS [Type], [m].[StartDate], [m].[EndDate], [m].[Price], COALESCE(SUM([p].[Amount]), 0.0) AS [Paid], COUNT(CASE
    WHEN [p].[PaymentId] IS NOT NULL THEN 1
END) AS [Count]
FROM [Memberships] AS [m]
LEFT JOIN [Payments] AS [p] ON [m].[MembershipId] = [p].[MembershipId]
INNER JOIN [Members] AS [m0] ON [m].[MemberId] = [m0].[MemberId]
INNER JOIN [MembershipTypes] AS [m1] ON [m].[TypeId] = [m1].[TypeId]
WHERE [m].[Status] = 'Active'
GROUP BY [m].[MembershipId], [m0].[LastName], [m0].[FirstName], [m0].[Phone], [m1].[Name], [m].[StartDate], [m].[EndDate], [m].[Price]
HAVING [m].[Price] - COALESCE(SUM([p].[Amount]), 0.0) >= @minDebt
ORDER BY [m].[Price] - COALESCE(SUM([p].[Amount]), 0.0) DESC