/* ============================================================================
   SafeGuard - Views and Stored Procedures
   Run AFTER the web app has created the database (first launch).
   ========================================================================== */
USE SafetyPlatformDb;
GO

/* ------------------------------ VIEWS ------------------------------------ */
CREATE OR ALTER VIEW dbo.vw_IncidentSummary
AS
SELECT i.Id, i.Title, i.IncidentDate, i.Location, i.Severity, i.Status,
       d.Name AS DepartmentName, w.FullName AS WorkerName
FROM   dbo.Incidents i
JOIN   dbo.Departments d ON d.Id = i.DepartmentId
LEFT JOIN dbo.Workers  w ON w.Id = i.WorkerId;
GO

CREATE OR ALTER VIEW dbo.vw_OverdueInvestigations
AS
SELECT v.Id AS InvestigationId, i.Title AS IncidentTitle, v.Investigator, v.DueDate,
       DATEDIFF(DAY, v.DueDate, GETDATE()) AS DaysOverdue, v.Status
FROM   dbo.Investigations v
JOIN   dbo.Incidents i ON i.Id = v.IncidentId
WHERE  v.Status <> 'Completed' AND v.DueDate < CAST(GETDATE() AS DATE);
GO

CREATE OR ALTER VIEW dbo.vw_ExpiringCertifications
AS
SELECT w.EmployeeCode, w.FullName, d.Name AS DepartmentName, w.CertificationExpiry,
       DATEDIFF(DAY, GETDATE(), w.CertificationExpiry) AS DaysLeft
FROM   dbo.Workers w
JOIN   dbo.Departments d ON d.Id = w.DepartmentId
WHERE  w.TrainingCertified = 0
   OR  w.CertificationExpiry <= DATEADD(DAY, 30, GETDATE());
GO

CREATE OR ALTER VIEW dbo.vw_PpeViolations
AS
SELECT w.EmployeeCode, w.FullName, d.Name AS DepartmentName, p.CheckDate,
       CASE WHEN p.HelmetWorn = 0 THEN 'Helmet ' ELSE '' END +
       CASE WHEN p.GlovesWorn = 0 THEN 'Gloves ' ELSE '' END +
       CASE WHEN p.SafetyShoesWorn = 0 THEN 'Shoes ' ELSE '' END +
       CASE WHEN p.SafetyJacketWorn = 0 THEN 'Jacket' ELSE '' END AS MissingPpe
FROM   dbo.PpeChecks p
JOIN   dbo.Workers w ON w.Id = p.WorkerId
JOIN   dbo.Departments d ON d.Id = w.DepartmentId
WHERE  p.HelmetWorn = 0 OR p.GlovesWorn = 0 OR p.SafetyShoesWorn = 0 OR p.SafetyJacketWorn = 0;
GO

CREATE OR ALTER VIEW dbo.vw_PendingCapa
AS
SELECT c.Id, c.Description, w.FullName AS ResponsibleEmployee, c.DueDate, c.Status,
       i.Title AS IncidentTitle
FROM   dbo.CapaActions c
JOIN   dbo.Investigations v ON v.Id = c.InvestigationId
JOIN   dbo.Incidents i ON i.Id = v.IncidentId
LEFT JOIN dbo.Workers w ON w.Id = c.AssignedToWorkerId
WHERE  c.Status <> 'Verified';
GO

/* ------------------------- STORED PROCEDURES ----------------------------- */
CREATE OR ALTER PROCEDURE dbo.usp_GetIncidentsBySeverity
    @Severity NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_IncidentSummary
    WHERE  Severity = @Severity
    ORDER BY IncidentDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CloseIncident
    @IncidentId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF NOT EXISTS (SELECT 1 FROM dbo.Incidents WHERE Id = @IncidentId)
            THROW 50001, 'Incident not found.', 1;

        UPDATE dbo.Incidents SET Status = 'Closed' WHERE Id = @IncidentId;
        UPDATE dbo.Investigations
           SET Status = 'Completed', CompletedOn = ISNULL(CompletedOn, GETDATE())
         WHERE IncidentId = @IncidentId AND Status <> 'Completed';
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_DepartmentSafetyReport
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @FromDate = ISNULL(@FromDate, DATEADD(YEAR, -1, GETDATE()));
    SET @ToDate   = ISNULL(@ToDate, GETDATE());

    SELECT d.Name AS Department,
           COUNT(i.Id) AS TotalIncidents,
           SUM(CASE WHEN i.Severity IN ('High','Critical') THEN 1 ELSE 0 END) AS SeriousIncidents,
           SUM(CASE WHEN i.Status <> 'Closed' THEN 1 ELSE 0 END) AS OpenIncidents
    FROM   dbo.Departments d
    LEFT JOIN dbo.Incidents i ON i.DepartmentId = d.Id
           AND CAST(i.IncidentDate AS DATE) BETWEEN @FromDate AND @ToDate
    GROUP BY d.Name
    ORDER BY TotalIncidents DESC;
END;
GO

/* ------------------------------ TEST CALLS ------------------------------- */
SELECT * FROM dbo.vw_IncidentSummary;
SELECT * FROM dbo.vw_OverdueInvestigations;
SELECT * FROM dbo.vw_PpeViolations;
SELECT * FROM dbo.vw_PendingCapa;
EXEC dbo.usp_GetIncidentsBySeverity @Severity = 'High';
EXEC dbo.usp_DepartmentSafetyReport;
-- EXEC dbo.usp_CloseIncident @IncidentId = 1;
GO
