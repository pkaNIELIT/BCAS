/*====================================================================
 PHASE 1 + 2 + 3 + 4 FINAL SQL (ALL 5 PAGE PAIRS)
 RUN THIS SCRIPT ONCE IN BCAS DATABASE (idempotent-safe)
====================================================================*/

USE [BCAS];
GO

/*-----------------------------*/
/* File --> BCAS_ProformaInvoice.aspx */
/*-----------------------------*/
-- UI-only page. No direct SQL object update.

/*-----------------------------*/
/* File --> BCAS_ProformaInvoice.aspx.cs */
/*-----------------------------*/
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

IF OBJECT_ID('dbo.ProformaInvoice_CandidateSelection', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ProformaInvoice_CandidateSelection
	(
		ID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
		ProformaInvoiceID BIGINT NOT NULL,
		Schedule_ID BIGINT NOT NULL,
		Registration_Number BIGINT NOT NULL,
		Candidate_Type VARCHAR(20) NOT NULL,
		Organisation_Code BIGINT NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_PICS_CreatedAt DEFAULT (GETDATE()),
		CreatedBy VARCHAR(100) NOT NULL,
		UpdatedAt DATETIME NOT NULL CONSTRAINT DF_PICS_UpdatedAt DEFAULT (GETDATE()),
		UpdatedBy VARCHAR(100) NOT NULL
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProformaInvoice_CandidateSelection') AND name = 'IX_PICS_PI_Reg')
	CREATE UNIQUE INDEX IX_PICS_PI_Reg ON dbo.ProformaInvoice_CandidateSelection(ProformaInvoiceID, Schedule_ID, Registration_Number);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProformaInvoice_CandidateSelection') AND name = 'IX_PICS_Schedule_Reg')
	CREATE INDEX IX_PICS_Schedule_Reg ON dbo.ProformaInvoice_CandidateSelection(Schedule_ID, Registration_Number);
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

/*-----------------------------*/
/* File --> BCASReconcillation.aspx */
/*-----------------------------*/
-- UI-only page. No direct SQL object update.

/*-----------------------------*/
/* File --> BCASReconcillation.aspx.cs */
/*-----------------------------*/
IF OBJECT_ID('dbo.PaymentReconciliationBatch', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaymentReconciliationBatch
	(
		BatchID INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
		UploadedFileName VARCHAR(255) NOT NULL,
		StoredFilePath VARCHAR(500) NOT NULL,
		UploadedAt DATETIME NOT NULL CONSTRAINT DF_PRB_UploadedAt DEFAULT (GETDATE()),
		ProcessedAt DATETIME NULL,
		UploadedBy VARCHAR(100) NOT NULL,
		BatchStatus VARCHAR(50) NOT NULL,
		TotalRows INT NOT NULL CONSTRAINT DF_PRB_TotalRows DEFAULT (0),
		SuccessfulRows INT NOT NULL CONSTRAINT DF_PRB_SuccessRows DEFAULT (0),
		FailedRows INT NOT NULL CONSTRAINT DF_PRB_FailedRows DEFAULT (0),
		DuplicateRows INT NOT NULL CONSTRAINT DF_PRB_DupRows DEFAULT (0),
		RefundRows INT NOT NULL CONSTRAINT DF_PRB_RefundRows DEFAULT (0),
		AmountMismatchRows INT NOT NULL CONSTRAINT DF_PRB_MismatchRows DEFAULT (0),
		UnknownRows INT NOT NULL CONSTRAINT DF_PRB_UnknownRows DEFAULT (0),
		AlreadyReconciledRows INT NOT NULL CONSTRAINT DF_PRB_AlreadyRows DEFAULT (0)
	);
END
GO

IF OBJECT_ID('dbo.PaymentReconciliationDetail', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaymentReconciliationDetail
	(
		DetailID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
		BatchID INT NOT NULL,
		TransactionID BIGINT NOT NULL,
		ReferenceNo VARCHAR(100) NULL,
		Amount DECIMAL(18,2) NULL,
		ReconciliationStatus VARCHAR(50) NOT NULL,
		StatusReason VARCHAR(500) NULL,
		CreatedAt DATETIME NOT NULL CONSTRAINT DF_PRD_CreatedAt DEFAULT (GETDATE())
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_PRD_PRB_BatchID')
BEGIN
	ALTER TABLE dbo.PaymentReconciliationDetail
	ADD CONSTRAINT FK_PRD_PRB_BatchID FOREIGN KEY (BatchID) REFERENCES dbo.PaymentReconciliationBatch(BatchID);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PaymentReconciliationDetail') AND name = 'IX_PRD_TransactionID')
	CREATE INDEX IX_PRD_TransactionID ON dbo.PaymentReconciliationDetail(TransactionID, ReconciliationStatus);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PaymentReconciliationBatch') AND name = 'IX_PRB_UploadedAt')
	CREATE INDEX IX_PRB_UploadedAt ON dbo.PaymentReconciliationBatch(UploadedAt DESC);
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

/*-----------------------------*/
/* File --> CourseWisePaymentDetails.aspx */
/*-----------------------------*/
-- UI-only page. No direct SQL object update.

/*-----------------------------*/
/* File --> CourseWisePaymentDetails.aspx.cs */
/*-----------------------------*/
IF OBJECT_ID('dbo.ExamNotificationLog', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ExamNotificationLog
	(
		NotificationID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
		TransactionID BIGINT NOT NULL,
		ProformaInvoiceID BIGINT NULL,
		Schedule_ID BIGINT NULL,
		Organisation_Code BIGINT NULL,
		NotificationType VARCHAR(50) NOT NULL,
		RecipientGroup VARCHAR(200) NULL,
		NotificationStatus VARCHAR(30) NOT NULL,
		TriggeredBy VARCHAR(100) NOT NULL,
		TriggeredAt DATETIME NOT NULL CONSTRAINT DF_ENL_TriggeredAt DEFAULT (GETDATE()),
		Remarks VARCHAR(500) NULL
	);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ExamNotificationLog') AND name = 'IX_ENL_TransactionID')
	CREATE INDEX IX_ENL_TransactionID ON dbo.ExamNotificationLog(TransactionID, TriggeredAt DESC);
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
		SELECT 1
		FROM dbo.PaymentReconciliationDetail d
		WHERE d.TransactionID = @TransactionId
		  AND d.ReconciliationStatus = 'SUCCESSFUL'
	)
	BEGIN
		RAISERROR('Verification allowed only for reconciled successful payment.', 16, 1);
		RETURN;
	END

	UPDATE ot
	   SET ot.Exam_Details_Verified = @IsVerified,
		   ot.Exam_Details_Verified_By = CASE WHEN @IsVerified = 1 THEN @VerifiedBy ELSE NULL END,
		   ot.Exam_Details_Verified_On = CASE WHEN @IsVerified = 1 THEN GETDATE() ELSE NULL END
	FROM dbo.Online_Transaction ot
	WHERE ot.Transaction_id = @TransactionId;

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
		   'Phase 3 notify action executed.'
	FROM dbo.Online_Transaction ot
	INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID
	WHERE ot.Transaction_id = @TransactionId;
END
GO

/*-----------------------------*/
/* File --> RepSuccessfullTransactionDetails.aspx */
/*-----------------------------*/
-- UI-only page. No direct SQL object update.

/*-----------------------------*/
/* File --> RepSuccessfullTransactionDetails.aspx.cs */
/*-----------------------------*/
IF OBJECT_ID('dbo.GetExamPaymentReconciliationReport', 'P') IS NOT NULL
	DROP PROCEDURE dbo.GetExamPaymentReconciliationReport;
GO
CREATE PROCEDURE dbo.GetExamPaymentReconciliationReport
(
	@Org BIGINT = 0,
	@FromDate DATE = NULL,
	@ToDate DATE = NULL,
	@ScheduleID BIGINT = 0,
	@StateFilter VARCHAR(100) = NULL
)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT
		pom.Payee_Organisation_Name,
		pi.ProformaInvoiceNo,
		pi.Schedule_ID,
		pi.NoOfCandidates AS LockedCandidateCount,
		ot.Amount_Recieved AS Reconciled_Amount,
		CONVERT(VARCHAR(10), ot.Response_Date, 103) AS Date_of_Payment,
		ot.Settled_On,
		ot.Settled_FileName,
		pi.PIStatus,
		ISNULL(pi.ExamStatus, 'PENDING') AS ExamStatus,
		ISNULL(pi.InvoiceEligibilityStatus, 'NOT_READY') AS Tax_Invoice_Status,
		ISNULL(d.ReconciliationStatus, 'NOT_RECONCILED') AS ReconciliationStatus,
		'' AS Candidate_Posted_State,
		'' AS Organisation_State
	FROM dbo.Online_Transaction ot
	INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID AND ISNULL(pi.IsLocked,0) = 1
	INNER JOIN dbo.Payee_Organisation_Master pom ON pom.Payee_Organisation_Code = pi.Payee_OrgCode
	OUTER APPLY
	(
		SELECT TOP (1) pd.ReconciliationStatus
		FROM dbo.PaymentReconciliationDetail pd
		WHERE pd.TransactionID = ot.Transaction_id
		ORDER BY pd.DetailID DESC
	) d
	WHERE ot.Response_Status_Code = '0300'
	  AND (@Org = 0 OR pi.Payee_OrgCode = @Org)
	  AND (@ScheduleID = 0 OR pi.Schedule_ID = @ScheduleID)
	  AND (@FromDate IS NULL OR CAST(ot.Response_Date AS DATE) >= @FromDate)
	  AND (@ToDate IS NULL OR CAST(ot.Response_Date AS DATE) <= @ToDate);
END
GO

/*-----------------------------*/
/* File --> ScheduleOrgWiseCandidateDetails.aspx */
/*-----------------------------*/
-- UI-only page. No direct SQL object update.

/*-----------------------------*/
/* File --> ScheduleOrgWiseCandidateDetails.aspx.cs */
/*-----------------------------*/
-- Existing procedure repCandidatesDataWithPayment should expose both candidate state and organisation state.
-- If organisation-state column is absent, add it in that procedure output as [Organisation State].

/*====================================================================
 END OF PHASE 1 + 2 + 3 + 4 FINAL SQL
====================================================================*/
