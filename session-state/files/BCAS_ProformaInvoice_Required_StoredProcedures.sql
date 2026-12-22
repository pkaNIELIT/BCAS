/*====================================================================
 BCAS_ProformaInvoice REQUIRED STORED PROCEDURES
 Page: BCASApplication/Forms/DetailsForms/BCAS_ProformaInvoice.aspx.cs
====================================================================*/

USE [BCAS];
GO

/* Method: objBCAS.getBCASCourseSchedule() -> SP: dbo.GetBCASCourseSchedule */
IF OBJECT_ID('dbo.GetBCASCourseSchedule', 'P') IS NULL
	EXEC('CREATE PROCEDURE dbo.GetBCASCourseSchedule AS BEGIN SET NOCOUNT ON; END');
GO
ALTER PROCEDURE dbo.GetBCASCourseSchedule
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		cs.Schedule_ID,
		cm.Course_Name + ' - Exam Date: ' + CONVERT(VARCHAR(10), cs.Date_of_Exam, 103) AS Course_Schedule
	FROM dbo.Course_Schedule cs
	INNER JOIN dbo.Course_Master cm ON cm.Course_Code = cs.Course_Code
	ORDER BY cs.Schedule_ID DESC;
END
GO

/* Method: objBCAS.getBCASApporvedCandidates(schedule, org) -> SP: dbo.GetBCASAcceptedCandidates */
IF OBJECT_ID('dbo.GetBCASAcceptedCandidates', 'P') IS NULL
	EXEC('CREATE PROCEDURE dbo.GetBCASAcceptedCandidates @Schedule_ID INT, @Organisation_Code INT AS BEGIN SET NOCOUNT ON; END');
GO
ALTER PROCEDURE dbo.GetBCASAcceptedCandidates
(
	@Schedule_ID INT,
	@Organisation_Code INT
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		CAST(nfc.Registration_No AS INT) AS Registration_Number,
		cr.Candidate_Name,
		cr.Sex_Code,
		ISNULL(dm.Description, '') AS Designation,
		ISNULL(qm.Description, '') AS Qualification,
		CONVERT(VARCHAR(20), cr.DOB, 103) AS DOB,
		cr.Mobile_No,
		nfc.BCAS_Approval_Status,
		ISNULL(som.Organisation_Name, '') AS Organisation_Name,
		nfc.Schedule_ID,
		ISNULL(nfc.Demand_Note_ID, 0) AS Demand_Note_ID
	FROM dbo.NOMINATIONS_FOR_COURSES nfc
	INNER JOIN dbo.Candidate_Registration cr
		ON cr.Registration_Number = nfc.Registration_No
	LEFT JOIN dbo.Designation_Master dm
		ON dm.Designation_Code = cr.Designation_Code
	LEFT JOIN dbo.Qualification_Master qm
		ON qm.Qualification_Code = cr.Educational_Qualification_Code
	LEFT JOIN dbo.Sponsoring_Organisation_Master som
		ON som.Organisation_Code = cr.Organisation_Code
	WHERE nfc.Schedule_ID = @Schedule_ID
	  AND nfc.BCAS_Approval_Status = 'Y'
	  AND (@Organisation_Code = 0 OR ISNULL(cr.BillerOrganisation_Code, 0) = @Organisation_Code)
	ORDER BY nfc.Registration_No;
END
GO

/* Method: objBCAS.getGetAllOrganisation() -> SP: dbo.GetAllOrganisation */
IF OBJECT_ID('dbo.GetAllOrganisation', 'P') IS NULL
	EXEC('CREATE PROCEDURE dbo.GetAllOrganisation AS BEGIN SET NOCOUNT ON; END');
GO
ALTER PROCEDURE dbo.GetAllOrganisation
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		som.Organisation_Code,
		som.Organisation_Name
	FROM dbo.Sponsoring_Organisation_Master som
	ORDER BY som.Organisation_Name;
END
GO
