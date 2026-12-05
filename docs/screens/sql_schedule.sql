DECLARE @f datetime2 = '2026-12-05T00:00:00.0000000';
DECLARE @t datetime2 = '2026-12-12T00:00:00.0000000';

SELECT [s].[StartTime], [a].[Name] AS [Activity], [a].[Level], [t].[LastName] + N' ' + [t].[FirstName] AS [Trainer], [h].[Name] AS [Hall], [s].[DurationMin], [s].[MaxParticipants], (
    SELECT COUNT(*)
    FROM [Bookings] AS [b]
    WHERE [b].[ScheduleId] = [s].[ScheduleId] AND [b].[Status] <> 'Cancelled') AS [Booked]
FROM [Schedule] AS [s]
INNER JOIN [Activities] AS [a] ON [s].[ActivityId] = [a].[ActivityId]
INNER JOIN [Trainers] AS [t] ON [s].[TrainerId] = [t].[TrainerId]
INNER JOIN [Halls] AS [h] ON [s].[HallId] = [h].[HallId]
WHERE [s].[StartTime] >= @f AND [s].[StartTime] < @t
ORDER BY [s].[StartTime], [h].[Name]