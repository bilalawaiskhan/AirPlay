-- Select the database in DemoDatabase.txt in SSMS before executing.
SELECT Name, Department, Degree, Semester, Skill FROM dbo.AspNetUsers;
SELECT Id, Name, Status FROM dbo.Venues;
SELECT b.Id, v.Name AS Court, u.Name AS OwnerName, DATEADD(hour,5,b.[Start]) AS StartPKT,
       DATEADD(hour,5,b.[End]) AS EndPKT, b.Status
FROM dbo.Bookings b JOIN dbo.Venues v ON v.Id=b.VenueId
JOIN dbo.AspNetUsers u ON u.Id=b.OwnerId ORDER BY b.[Start] DESC;
SELECT Id, BookingId, Title, Result FROM dbo.Games;
SELECT GameId, TeamId, Status, Side, Attendance FROM dbo.Seats;
SELECT Status, COUNT(*) AS Cases FROM dbo.Tickets GROUP BY Status;
SELECT COUNT(*) AS Notifications FROM dbo.Notices;
SELECT COUNT(*) AS FeedbackEvents FROM dbo.Ratings;
SELECT COUNT(*) AS AuditEvents FROM dbo.Audits;
