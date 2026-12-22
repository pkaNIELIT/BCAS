/*====================================================================
 BCAS FINAL ROLLOUT SQL (PHASE 1 TO PHASE 7)
 ONE-TIME EXECUTION SCRIPT
====================================================================*/

USE [BCAS];
GO

/*====================================================================
 SAFETY BACKUP SECTION (TABLE STRUCTURE + STORED PROCEDURE DEFINITIONS)
====================================================================*/

IF OBJECT_ID('dbo.BCAS_ObjectDefinitionBackup', 'U') IS NULL
BEGIN



	CREATE TABLE dbo.BCAS_ObjectDefinitionBackup
	(
		BackupID BIGINT IDENTITY(1,1) PRIMARY KEY,
		BackupTag VARCHAR(100) NOT NULL,
		ObjectType VARCHAR(20) NOT NULL,
		ObjectName SYSNAME NOT NULL,
		ObjectDefinition NVARCHAR(MAX) NULL,
		CapturedAt DATETIME NOT NULL CONSTRAINT DF_BCAS_ObjectDef_CapturedAt DEFAULT(GETDATE())
	);



END
GO

IF OBJECT_ID('dbo.BCAS_TableStructureBackup', 'U') IS NULL
BEGIN




	CREATE TABLE dbo.BCAS_TableStructureBackup
	(
		BackupID BIGINT IDENTITY(1,1) PRIMARY KEY,
		BackupTag VARCHAR(100) NOT NULL,
		TableName SYSNAME NOT NULL,
		ColumnName SYSNAME NOT NULL,
		DataType VARCHAR(128) NOT NULL,
		MaxLength INT NULL,
		PrecisionValue INT NULL,
		ScaleValue INT NULL,
		IsNullable BIT NOT NULL,
		ColumnDefault NVARCHAR(MAX) NULL,
		CapturedAt DATETIME NOT NULL CONSTRAINT DF_BCAS_TableStruct_CapturedAt DEFAULT(GETDATE())
	);




END
GO





DECLARE @BackupTag VARCHAR(100) = 'PHASE1_TO_PHASE7_' + REPLACE(REPLACE(CONVERT(VARCHAR(19), GETDATE(), 120), '-', ''), ':', '');







INSERT INTO dbo.BCAS_ObjectDefinitionBackup (BackupTag, ObjectType, ObjectName, ObjectDefinition)
SELECT @BackupTag,
	   o.type_desc,
	   o.name,
	   m.definition
FROM sys.objects o
LEFT JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.type IN ('P','V','FN','IF','TF','TR')
  AND o.name IN
  (
	'InsertDemandNote','UpdateCandDemandNote','UpdateCandidatesPaymentStatus',
	'GetBCASCourseSchedule','GetBCASAcceptedCandidates','GetAllOrganisation','GetAllPayee_Organisation_Master',
	'repSuccessfullTransactionDetails','repCandidatesDataWithPayment',
	'GetCourseWisePaymentDetails','GetPaymentDetailsForTaxInvoice',
	'PaymentLastDate','FinalizeProformaInvoiceCandidateSelection','GetLockedProformaInvoiceCandidates',
	'GetPaymentReconciliationSummary','GetReconciledSuccessfulPayments','VerifyExamDetailsFromReconciledPayment',
	'MarkExamCompletedAndNotify','GetExamPaymentReconciliationReport','ApproveContinueWithoutPayment',
	'SaveSignedTaxInvoiceFile','updatePayeeOrg','updatePayeeOrgScreeners'
  );






INSERT INTO dbo.BCAS_TableStructureBackup
(
	BackupTag, TableName, ColumnName, DataType, MaxLength, PrecisionValue, ScaleValue, IsNullable, ColumnDefault
)
SELECT
	@BackupTag,
	t.name,
	c.name,
	ty.name,
	c.max_length,
	c.precision,
	c.scale,
	c.is_nullable,
	dc.definition
FROM sys.tables t
INNER JOIN sys.columns c ON c.object_id = t.object_id
INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
LEFT JOIN sys.default_constraints dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
WHERE t.name IN
(
	'Proforma_Invoice','Online_Transaction','NOMINATIONS_FOR_COURSES',
	'ProformaInvoice_CandidateSelection','PaymentReconciliationBatch','PaymentReconciliationDetail',
	'ExamNotificationLog','TaxInvoice_Upload_Tracking','ContinueWithoutPaymentApproval','PaymentWindowIssueLog'
);
GO



















/*====================================================================
 BASELINE PROCEDURES REQUIRED BY BCAS_ProformaInvoice PAGE
 (create/refresh so one-time rollout script is self-sufficient)
====================================================================*/



/*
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


*/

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

/*====================================================================
 PREREQUISITE PROCEDURE CHECK (FOR UPDATED PAGES)
====================================================================*/
DECLARE @MissingProcList NVARCHAR(MAX) = N'';

;WITH RequiredProc AS
(
    SELECT ProcName FROM (VALUES
        ('GetBCASCourseSchedule'),
        ('GetBCASAcceptedCandidates'),
        ('GetAllOrganisation'),
        ('GetAllPayee_Organisation_Master'),
        ('PaymentLastDate'),
        ('InsertDemandNote'),
        ('UpdateCandDemandNote'),
        ('UpdateCandidatesPaymentStatus'),
        ('GetCourseWisePaymentDetails'),
        ('repSuccessfullTransactionDetails'),
        ('repCandidatesDataWithPayment'),
        ('SaveSignedTaxInvoiceFile'),
        ('updatePayeeOrg'),
        ('updatePayeeOrgScreeners')
    ) AS X(ProcName)
)
SELECT @MissingProcList = @MissingProcList + CASE WHEN @MissingProcList = N'' THEN N'' ELSE N', ' END + rp.ProcName
FROM RequiredProc rp
WHERE OBJECT_ID(N'dbo.' + rp.ProcName, 'P') IS NULL;

IF (@MissingProcList <> N'')
BEGIN
    RAISERROR('Prerequisite stored procedures missing: %s', 16, 1, @MissingProcList);
    RETURN;
END
GO

/*====================================================================
 PHASE 1: PI CANDIDATE LOCKING
====================================================================*/

IF COL_LENGTH('dbo.Proforma_Invoice', 'PaymentMode') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD PaymentMode VARCHAR(30) NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'IsLocked') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD IsLocked BIT NOT NULL CONSTRAINT DF_Proforma_Invoice_IsLocked DEFAULT (0);

IF COL_LENGTH('dbo.Proforma_Invoice', 'LockedAt') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD LockedAt DATETIME NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'LockedBy') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD LockedBy VARCHAR(100) NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'PIStatus') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD PIStatus VARCHAR(30) NOT NULL CONSTRAINT DF_Proforma_Invoice_PIStatus DEFAULT ('GENERATED');

IF OBJECT_ID('dbo.ProformaInvoice_CandidateSelection', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ProformaInvoice_CandidateSelection
	(
		ID BIGINT IDENTITY(1,1) PRIMARY KEY,
		ProformaInvoiceID BIGINT NOT NULL,
		Schedule_ID BIGINT NOT NULL,
		Registration_Number BIGINT NOT NULL,
		Candidate_Type VARCHAR(20) NOT NULL,
		Organisation_Code BIGINT NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_PICS_CreatedAt DEFAULT(GETDATE()),
		CreatedBy VARCHAR(100) NOT NULL,
		UpdatedAt DATETIME NOT NULL CONSTRAINT DF_PICS_UpdatedAt DEFAULT(GETDATE()),
		UpdatedBy VARCHAR(100) NOT NULL
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProformaInvoice_CandidateSelection') AND name = 'IX_PICS_PI_Reg')
	CREATE UNIQUE INDEX IX_PICS_PI_Reg ON dbo.ProformaInvoice_CandidateSelection(ProformaInvoiceID, Schedule_ID, Registration_Number);
GO

IF OBJECT_ID('dbo.FinalizeProformaInvoiceCandidateSelection', 'P') IS NOT NULL
	DROP PROCEDURE dbo.FinalizeProformaInvoiceCandidateSelection;
GO
CREATE PROCEDURE dbo.FinalizeProformaInvoiceCandidateSelection
(
	@ProformaInvoiceID BIGINT,
	@Schedule_ID BIGINT,
	@PaymentMode VARCHAR(30),
	@LockedBy VARCHAR(100)
)
AS
BEGIN
	SET NOCOUNT ON;

	IF NOT EXISTS (SELECT 1 FROM dbo.Proforma_Invoice WHERE ID = @ProformaInvoiceID)
	BEGIN
		RAISERROR('Proforma invoice not found.', 16, 1);
		RETURN;
	END

	UPDATE dbo.Proforma_Invoice
	   SET PaymentMode = @PaymentMode,
		   IsLocked = 1,
		   LockedAt = GETDATE(),
		   LockedBy = @LockedBy,
		   PIStatus = 'LOCKED'
	 WHERE ID = @ProformaInvoiceID
	   AND Schedule_ID = @Schedule_ID;
END
GO

IF OBJECT_ID('dbo.GetLockedProformaInvoiceCandidates', 'P') IS NOT NULL
	DROP PROCEDURE dbo.GetLockedProformaInvoiceCandidates;
GO
CREATE PROCEDURE dbo.GetLockedProformaInvoiceCandidates
(
	@Schedule_ID BIGINT,
	@Registration_Number BIGINT = NULL
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT sel.ID,
		   sel.ProformaInvoiceID,
		   sel.Schedule_ID,
		   sel.Registration_Number,
		   sel.Candidate_Type,
		   sel.Organisation_Code,
		   pi.ProformaInvoiceNo,
		   pi.PIStatus,
		   pi.PaymentMode,
		   pi.IsLocked,
		   pi.LockedAt,
		   pi.LockedBy
	FROM dbo.ProformaInvoice_CandidateSelection sel
	INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = sel.ProformaInvoiceID
	WHERE sel.Schedule_ID = @Schedule_ID
	  AND ISNULL(pi.IsLocked, 0) = 1
	  AND (@Registration_Number IS NULL OR sel.Registration_Number = @Registration_Number)
	ORDER BY sel.Registration_Number;
END
GO

/*====================================================================
 PHASE 2: RECONCILIATION
====================================================================*/

IF OBJECT_ID('dbo.PaymentReconciliationBatch', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaymentReconciliationBatch
	(
		BatchID INT IDENTITY(1,1) PRIMARY KEY,
		UploadedFileName VARCHAR(255) NOT NULL,
		StoredFilePath VARCHAR(500) NOT NULL,
		UploadedAt DATETIME NOT NULL CONSTRAINT DF_PRB_UploadedAt DEFAULT(GETDATE()),
		ProcessedAt DATETIME NULL,
		UploadedBy VARCHAR(100) NOT NULL,
		BatchStatus VARCHAR(50) NOT NULL,
		TotalRows INT NOT NULL CONSTRAINT DF_PRB_TotalRows DEFAULT(0),
		SuccessfulRows INT NOT NULL CONSTRAINT DF_PRB_SuccessRows DEFAULT(0),
		FailedRows INT NOT NULL CONSTRAINT DF_PRB_FailedRows DEFAULT(0),
		DuplicateRows INT NOT NULL CONSTRAINT DF_PRB_DupRows DEFAULT(0),
		RefundRows INT NOT NULL CONSTRAINT DF_PRB_RefundRows DEFAULT(0),
		AmountMismatchRows INT NOT NULL CONSTRAINT DF_PRB_MismatchRows DEFAULT(0),
		UnknownRows INT NOT NULL CONSTRAINT DF_PRB_UnknownRows DEFAULT(0),
		AlreadyReconciledRows INT NOT NULL CONSTRAINT DF_PRB_AlreadyRows DEFAULT(0)
	);
END
GO

IF OBJECT_ID('dbo.PaymentReconciliationDetail', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaymentReconciliationDetail
	(
		DetailID BIGINT IDENTITY(1,1) PRIMARY KEY,
		BatchID INT NOT NULL,
		TransactionID BIGINT NOT NULL,
		ReferenceNo VARCHAR(100) NULL,
		Amount DECIMAL(18,2) NULL,
		ReconciliationStatus VARCHAR(50) NOT NULL,
		StatusReason VARCHAR(500) NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_PRD_CreatedAt DEFAULT(GETDATE())
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_PRD_PRB_BatchID')
BEGIN
	ALTER TABLE dbo.PaymentReconciliationDetail
	ADD CONSTRAINT FK_PRD_PRB_BatchID FOREIGN KEY (BatchID) REFERENCES dbo.PaymentReconciliationBatch(BatchID);
END
GO

IF OBJECT_ID('dbo.GetPaymentReconciliationSummary', 'P') IS NOT NULL
	DROP PROCEDURE dbo.GetPaymentReconciliationSummary;
GO
CREATE PROCEDURE dbo.GetPaymentReconciliationSummary
(
	@BatchID INT
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT BatchID,
		   UploadedFileName,
		   UploadedAt,
		   UploadedBy,
		   BatchStatus,
		   TotalRows,
		   SuccessfulRows,
		   FailedRows,
		   DuplicateRows,
		   RefundRows,
		   AmountMismatchRows,
		   UnknownRows,
		   AlreadyReconciledRows
	FROM dbo.PaymentReconciliationBatch
	WHERE BatchID = @BatchID;
END
GO

IF OBJECT_ID('dbo.GetReconciledSuccessfulPayments', 'P') IS NOT NULL
	DROP PROCEDURE dbo.GetReconciledSuccessfulPayments;
GO
CREATE PROCEDURE dbo.GetReconciledSuccessfulPayments
(
	@TransactionID BIGINT = NULL
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT d.DetailID,
		   d.BatchID,
		   d.TransactionID,
		   d.ReferenceNo,
		   d.Amount,
		   d.ReconciliationStatus,
		   d.StatusReason,
		   d.CreatedAt
	FROM dbo.PaymentReconciliationDetail d
	WHERE d.ReconciliationStatus = 'SUCCESSFUL'
	  AND (@TransactionID IS NULL OR d.TransactionID = @TransactionID)
	ORDER BY d.DetailID DESC;
END
GO

/*====================================================================
 PHASE 3: VERIFICATION GATE
====================================================================*/

IF COL_LENGTH('dbo.Proforma_Invoice', 'ExamStatus') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD ExamStatus VARCHAR(30) NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'ExamVerifiedAt') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD ExamVerifiedAt DATETIME NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'ExamCompletedAt') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD ExamCompletedAt DATETIME NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'ExamVerifiedBy') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD ExamVerifiedBy VARCHAR(100) NULL;

IF COL_LENGTH('dbo.Proforma_Invoice', 'InvoiceEligibilityStatus') IS NULL
	ALTER TABLE dbo.Proforma_Invoice ADD InvoiceEligibilityStatus VARCHAR(50) NULL;
GO

IF OBJECT_ID('dbo.VerifyExamDetailsFromReconciledPayment', 'P') IS NOT NULL
	DROP PROCEDURE dbo.VerifyExamDetailsFromReconciledPayment;
GO
CREATE PROCEDURE dbo.VerifyExamDetailsFromReconciledPayment
(
	@TransactionId INT,
	@IsVerified BIT,
	@VerifiedBy VARCHAR(100)
)
AS
BEGIN
	SET NOCOUNT ON;

	IF NOT EXISTS
	(
		SELECT 1 FROM dbo.PaymentReconciliationDetail
		WHERE TransactionID = @TransactionId
		  AND ReconciliationStatus = 'SUCCESSFUL'
	)
	BEGIN
		RAISERROR('Verification allowed only for reconciled successful payment.', 16, 1);
		RETURN;
	END

	UPDATE dbo.Online_Transaction
	   SET Exam_Details_Verified = @IsVerified,
		   Exam_Details_Verified_By = CASE WHEN @IsVerified = 1 THEN @VerifiedBy ELSE NULL END,
		   Exam_Details_Verified_On = CASE WHEN @IsVerified = 1 THEN GETDATE() ELSE NULL END
	 WHERE Transaction_id = @TransactionId;

	UPDATE pi
	   SET pi.ExamStatus = CASE WHEN @IsVerified = 1 THEN 'VERIFIED' ELSE 'PENDING' END,
		   pi.ExamVerifiedAt = CASE WHEN @IsVerified = 1 THEN GETDATE() ELSE NULL END,
		   pi.ExamVerifiedBy = CASE WHEN @IsVerified = 1 THEN @VerifiedBy ELSE NULL END,
		   pi.InvoiceEligibilityStatus = CASE WHEN @IsVerified = 1 THEN 'ELIGIBLE' ELSE 'NOT_READY' END,
		   pi.PIStatus = CASE WHEN @IsVerified = 1 THEN 'VERIFIED' ELSE pi.PIStatus END
	FROM dbo.Proforma_Invoice pi
	INNER JOIN dbo.Online_Transaction ot ON ot.ProformaInvoiceID = pi.ID
	WHERE ot.Transaction_id = @TransactionId;
END
GO

/*====================================================================
 PHASE 5: EMAIL/NOTIFICATION AUDIT
====================================================================*/

IF OBJECT_ID('dbo.ExamNotificationLog', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ExamNotificationLog
	(
		NotificationID BIGINT IDENTITY(1,1) PRIMARY KEY,
		TransactionID BIGINT NOT NULL,
		ProformaInvoiceID BIGINT NULL,
		Schedule_ID BIGINT NULL,
		Organisation_Code BIGINT NULL,
		NotificationType VARCHAR(50) NOT NULL,
		RecipientGroup VARCHAR(200) NULL,
		NotificationStatus VARCHAR(30) NOT NULL,
		TriggeredBy VARCHAR(100) NOT NULL,
		TriggeredAt DATETIME NOT NULL CONSTRAINT DF_ENL_TriggeredAt DEFAULT(GETDATE()),
		Remarks VARCHAR(500) NULL
	);
END
GO

IF OBJECT_ID('dbo.MarkExamCompletedAndNotify', 'P') IS NOT NULL
	DROP PROCEDURE dbo.MarkExamCompletedAndNotify;
GO
CREATE PROCEDURE dbo.MarkExamCompletedAndNotify
(
	@TransactionId INT,
	@TriggeredBy VARCHAR(100)
)
AS
BEGIN
	SET NOCOUNT ON;

	IF NOT EXISTS (SELECT 1 FROM dbo.Online_Transaction WHERE Transaction_id = @TransactionId AND ISNULL(Exam_Details_Verified,0) = 1)
	BEGIN
		RAISERROR('Exam details must be verified before notification.', 16, 1);
		RETURN;
	END

	UPDATE pi
	   SET pi.ExamStatus = 'EXAM_COMPLETED',
		   pi.ExamCompletedAt = GETDATE(),
		   pi.PIStatus = 'EXAM_COMPLETED',
		   pi.InvoiceEligibilityStatus = 'ELIGIBLE'
	FROM dbo.Proforma_Invoice pi
	INNER JOIN dbo.Online_Transaction ot ON ot.ProformaInvoiceID = pi.ID
	WHERE ot.Transaction_id = @TransactionId;

	INSERT INTO dbo.ExamNotificationLog
	(
		TransactionID,
		ProformaInvoiceID,
		Schedule_ID,
		Organisation_Code,
		NotificationType,
		RecipientGroup,
		NotificationStatus,
		TriggeredBy,
		TriggeredAt,
		Remarks
	)
	SELECT ot.Transaction_id,
		   pi.ID,
		   pi.Schedule_ID,
		   pi.Payee_OrgCode,
		   'VERIFY_OR_COMPLETE',
		   'SPONSORING_ORG,PAYEE_ORG,FINANCE,EXAM_SECTION',
		   'LOGGED',
		   @TriggeredBy,
		   GETDATE(),
		   'Phase 5 notify action executed.'
	FROM dbo.Online_Transaction ot
	INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID
	WHERE ot.Transaction_id = @TransactionId;
END
GO

/*====================================================================
 PHASE 6: INVOICE LINKAGE
====================================================================*/

/* NOTE:
   Existing SaveSignedTaxInvoiceFile procedure is expected to persist uploaded file path
   against transaction/schedule/org. Page-level gate now enforces:
   - Locked PI
   - Reconciled successful payment
   - Verified/completed exam status
   - Candidate count == locked PI count (unless approved exception)
*/

/*====================================================================
 PHASE 7: CONDITIONAL APPROVAL WORKFLOW
====================================================================*/

IF OBJECT_ID('dbo.ContinueWithoutPaymentApproval', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ContinueWithoutPaymentApproval
	(
		ApprovalID BIGINT IDENTITY(1,1) PRIMARY KEY,
		TransactionID BIGINT NOT NULL,
		ProformaInvoiceID BIGINT NULL,
		Schedule_ID BIGINT NULL,
		Organisation_Code BIGINT NULL,
		IsApproved BIT NOT NULL CONSTRAINT DF_CWPA_IsApproved DEFAULT(0),
		ApprovalReference VARCHAR(100) NULL,
		ApprovedBy VARCHAR(100) NULL,
		ApprovalReason VARCHAR(1000) NULL,
		ExpiryDate DATE NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_CWPA_CreatedAt DEFAULT(GETDATE()),
		UpdatedAt DATETIME NULL
	);
END
GO

IF OBJECT_ID('dbo.PaymentWindowIssueLog', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaymentWindowIssueLog
	(
		IssueID BIGINT IDENTITY(1,1) PRIMARY KEY,
		PageName VARCHAR(100) NOT NULL,
		ScheduleID BIGINT NULL,
		OrganisationCode BIGINT NULL,
		UserId VARCHAR(100) NULL,
		BrowserTime VARCHAR(50) NULL,
		Remarks VARCHAR(1000) NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_PWIL_CreatedAt DEFAULT(GETDATE())
	);
END
GO

IF OBJECT_ID('dbo.ApproveContinueWithoutPayment', 'P') IS NOT NULL
	DROP PROCEDURE dbo.ApproveContinueWithoutPayment;
GO
CREATE PROCEDURE dbo.ApproveContinueWithoutPayment
(
	@TransactionID BIGINT,
	@ApprovalReference VARCHAR(100),
	@ApprovedBy VARCHAR(100),
	@ApprovalReason VARCHAR(1000),
	@ExpiryDate DATE = NULL
)
AS
BEGIN
	SET NOCOUNT ON;

	MERGE dbo.ContinueWithoutPaymentApproval AS tgt
	USING (SELECT @TransactionID AS TransactionID) src
	   ON tgt.TransactionID = src.TransactionID
	WHEN MATCHED THEN
		UPDATE SET
			IsApproved = 1,
			ApprovalReference = @ApprovalReference,
			ApprovedBy = @ApprovedBy,
			ApprovalReason = @ApprovalReason,
			ExpiryDate = @ExpiryDate,
			UpdatedAt = GETDATE()
	WHEN NOT MATCHED THEN
		INSERT (TransactionID, IsApproved, ApprovalReference, ApprovedBy, ApprovalReason, ExpiryDate, CreatedAt)
		VALUES (@TransactionID, 1, @ApprovalReference, @ApprovedBy, @ApprovalReason, @ExpiryDate, GETDATE());
END
GO

/*====================================================================
 PHASE 4 REPORT PROCEDURE (ENHANCED)
====================================================================*/

IF OBJECT_ID('dbo.GetExamPaymentReconciliationReport', 'P') IS NOT NULL
	DROP PROCEDURE dbo.GetExamPaymentReconciliationReport;
GO
CREATE PROCEDURE dbo.GetExamPaymentReconciliationReport
(
	@Org BIGINT = 0,
	@FromDate DATE = NULL,
	@ToDate DATE = NULL,
	@ScheduleID BIGINT = 0,
	@CourseFilter VARCHAR(200) = NULL,
	@StateFilter VARCHAR(100) = NULL
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		cm.Course_Name,
		pi.Schedule_ID,
		pom.Payee_Organisation_Name,
		som.Organisation_Name AS Sponsoring_Organisation,
		CASE WHEN ISNULL(pi.Sponsoring_OrgCode, 0) <> ISNULL(pi.Payee_OrgCode, 0) THEN pom.Payee_Organisation_Name ELSE '' END AS Biller_Organisation,
		pi.ProformaInvoiceNo,
		pi.PIStatus,
		pi.NoOfCandidates AS LockedCandidateCount,
		ot.Amount_Recieved AS ReconciledSuccessfulAmount,
		CONVERT(VARCHAR(10), ot.Response_Date, 103) AS ReconciledDate,
		CASE
			WHEN d.ReconciliationStatus IN ('SUCCESSFUL','FAILED','REFUND','DUPLICATE') THEN d.ReconciliationStatus
			ELSE ISNULL(d.ReconciliationStatus, 'FAILED')
		END AS PaymentStatus,
		ISNULL(pi.ExamStatus, 'PENDING') AS ExamVerificationStatus,
		ISNULL(ti.Upload_Status, 'NOT_UPLOADED') AS TaxInvoiceStatus,
		CONVERT(VARCHAR(10), ISNULL(pi.ExamCompletedAt, pi.ExamVerifiedAt), 103) AS ExamCompletionOrVerificationDate,
		'' AS Candidate_Posted_State,
		'' AS Organisation_State
	FROM dbo.Online_Transaction ot
	INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID AND ISNULL(pi.IsLocked,0) = 1
	INNER JOIN dbo.Course_Schedule cs ON cs.Schedule_ID = pi.Schedule_ID
	INNER JOIN dbo.Course_Master cm ON cm.Course_Code = cs.Course_Code
	INNER JOIN dbo.Payee_Organisation_Master pom ON pom.Payee_Organisation_Code = pi.Payee_OrgCode
	LEFT JOIN dbo.Sponsoring_Organisation_Master som ON som.Organisation_Code = pi.Sponsoring_OrgCode
	LEFT JOIN dbo.TaxInvoice_Upload_Tracking ti ON ti.Transaction_id = ot.Transaction_id
	OUTER APPLY
	(
		SELECT TOP (1) pd.ReconciliationStatus
		FROM dbo.PaymentReconciliationDetail pd
		WHERE pd.TransactionID = ot.Transaction_id
		ORDER BY pd.DetailID DESC
	) d
	WHERE (@Org = 0 OR pi.Payee_OrgCode = @Org)
	  AND (@ScheduleID = 0 OR pi.Schedule_ID = @ScheduleID)
	  AND (@FromDate IS NULL OR CAST(ot.Response_Date AS DATE) >= @FromDate)
	  AND (@ToDate IS NULL OR CAST(ot.Response_Date AS DATE) <= @ToDate)
	  AND (@CourseFilter IS NULL OR @CourseFilter = '' OR cm.Course_Name LIKE '%' + @CourseFilter + '%');
END
GO

/*====================================================================
 END
====================================================================*/
PRINT 'Phase 1 to Phase 7 rollout script completed. Backup tag entries are in BCAS_ObjectDefinitionBackup and BCAS_TableStructureBackup.';
GO
