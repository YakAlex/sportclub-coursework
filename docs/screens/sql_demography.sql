DECLARE @today date = '2026-12-05';
DECLARE @today_Month int = 12;
DECLARE @today_Day int = 5;

SELECT [m0].[Group], [m0].[Gender], COUNT(*) AS [Count]
FROM (
    SELECT [m].[Gender], CASE
        WHEN DATEDIFF(year, [m].[BirthDate], @today) - CASE
            WHEN DATEPART(month, [m].[BirthDate]) > @today_Month OR (DATEPART(month, [m].[BirthDate]) = @today_Month AND DATEPART(day, [m].[BirthDate]) > @today_Day) THEN 1
            ELSE 0
        END < 18 THEN N'14–17'
        WHEN DATEDIFF(year, [m].[BirthDate], @today) - CASE
            WHEN DATEPART(month, [m].[BirthDate]) > @today_Month OR (DATEPART(month, [m].[BirthDate]) = @today_Month AND DATEPART(day, [m].[BirthDate]) > @today_Day) THEN 1
            ELSE 0
        END < 25 THEN N'18–24'
        WHEN DATEDIFF(year, [m].[BirthDate], @today) - CASE
            WHEN DATEPART(month, [m].[BirthDate]) > @today_Month OR (DATEPART(month, [m].[BirthDate]) = @today_Month AND DATEPART(day, [m].[BirthDate]) > @today_Day) THEN 1
            ELSE 0
        END < 35 THEN N'25–34'
        WHEN DATEDIFF(year, [m].[BirthDate], @today) - CASE
            WHEN DATEPART(month, [m].[BirthDate]) > @today_Month OR (DATEPART(month, [m].[BirthDate]) = @today_Month AND DATEPART(day, [m].[BirthDate]) > @today_Day) THEN 1
            ELSE 0
        END < 45 THEN N'35–44'
        WHEN DATEDIFF(year, [m].[BirthDate], @today) - CASE
            WHEN DATEPART(month, [m].[BirthDate]) > @today_Month OR (DATEPART(month, [m].[BirthDate]) = @today_Month AND DATEPART(day, [m].[BirthDate]) > @today_Day) THEN 1
            ELSE 0
        END < 55 THEN N'45–54'
        ELSE N'55+'
    END AS [Group]
    FROM [Members] AS [m]
) AS [m0]
GROUP BY [m0].[Group], [m0].[Gender]
ORDER BY [m0].[Group]