/* ============================================================================
   SafeGuard - SQL Server demo script  (Unit V : SQL Server For Backend)
   Run AFTER the web app has started once (EF Core creates the database and
   tables, and seeds demo data).  Database: SafetyPlatformDb
   Covers: DDL, DML, constraints, clauses, operators, joins
   ========================================================================== */
USE SafetyPlatformDb;
GO

/* ---------- 1. DDL + constraints (separate table, safe to re-run) ---------- */
IF OBJECT_ID('dbo.SafetyTraining', 'U') IS NOT NULL DROP TABLE dbo.SafetyTraining;
GO
CREATE TABLE dbo.SafetyTraining
(
    TrainingId   INT IDENTITY(1,1) CONSTRAINT PK_SafetyTraining PRIMARY KEY,
    WorkerId     INT          NOT NULL CONSTRAINT FK_Training_Worker REFERENCES dbo.Workers(Id) ON DELETE CASCADE,
    CourseName   NVARCHAR(100) NOT NULL,
    Hours        INT          NOT NULL CONSTRAINT CK_Training_Hours CHECK (Hours BETWEEN 1 AND 40),
    CompletedOn  DATE         NOT NULL CONSTRAINT DF_Training_Date DEFAULT (CAST(GETDATE() AS DATE)),
    CONSTRAINT UQ_Training UNIQUE (WorkerId, CourseName)
);
GO

/* ---------- 2. DML : INSERT / UPDATE / DELETE / SELECT ---------- */
INSERT INTO dbo.SafetyTraining (WorkerId, CourseName, Hours)
SELECT TOP 3 Id, N'Fire Safety Basics', 4 FROM dbo.Workers ORDER BY Id;

INSERT INTO dbo.SafetyTraining (WorkerId, CourseName, Hours)
SELECT TOP 2 Id, N'Lockout / Tagout', 8 FROM dbo.Workers ORDER BY Id;

UPDATE dbo.SafetyTraining SET Hours = Hours + 1 WHERE CourseName = N'Lockout / Tagout';

DELETE FROM dbo.SafetyTraining WHERE CourseName = N'Fire Safety Basics' AND Hours < 3;

SELECT * FROM dbo.SafetyTraining;
GO

/* ---------- 3. Clauses & operators ---------- */
-- WHERE, AND/OR, IN, BETWEEN, LIKE, ORDER BY
SELECT Id, Title, Severity, IncidentDate
FROM   dbo.Incidents
WHERE  Severity IN ('High', 'Critical')
  AND  IncidentDate BETWEEN DATEADD(DAY, -90, GETDATE()) AND GETDATE()
  AND  Title LIKE '%fire%' OR Title LIKE '%chemical%'
ORDER BY IncidentDate DESC;

-- GROUP BY / HAVING / aggregates
SELECT Severity, COUNT(*) AS Total
FROM   dbo.Incidents
GROUP BY Severity
HAVING COUNT(*) >= 1
ORDER BY Total DESC;

-- TOP / DISTINCT / IS NULL
SELECT DISTINCT TOP 5 Location FROM dbo.Incidents WHERE WorkerId IS NOT NULL;

/* ---------- 4. Joins ---------- */
-- INNER JOIN
SELECT i.Id, i.Title, d.Name AS Department, w.FullName AS Worker
FROM   dbo.Incidents i
INNER JOIN dbo.Departments d ON d.Id = i.DepartmentId
INNER JOIN dbo.Workers     w ON w.Id = i.WorkerId;

-- LEFT JOIN : departments with no incidents show NULL
SELECT d.Name, COUNT(i.Id) AS IncidentCount
FROM   dbo.Departments d
LEFT JOIN dbo.Incidents i ON i.DepartmentId = d.Id
GROUP BY d.Name;

-- RIGHT JOIN / FULL OUTER JOIN
SELECT d.Name, w.FullName
FROM   dbo.Departments d
FULL OUTER JOIN dbo.Workers w ON w.DepartmentId = d.Id;

-- SELF-style / sub-query
SELECT FullName FROM dbo.Workers
WHERE  Id IN (SELECT WorkerId FROM dbo.Incidents WHERE Severity = 'Critical');
GO
