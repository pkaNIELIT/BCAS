/*====================================================================
 PHASE 1 SQL (ALL 5 PAGES) - PI CANDIDATE LOCKING BASELINE
====================================================================*/

/*-----------------------------*/


/*File --> BCAS_ProformaInvoice.aspx*/
/*-----------------------------*/
-- UI-only file. No direct SQL object change required.


/*-----------------------------*/
/*File --> BCAS_ProformaInvoice.aspx.cs*/
/*-----------------------------*/


/*
-- [PHASE 1 | ITEM A.9/A.10] Add payment mode + lock/status columns on PI table.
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

-- [PHASE 1 | ITEM A.5] Snapshot table for locked PI candidate list.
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

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PICS_PI_Reg' AND object_id = OBJECT_ID('dbo.ProformaInvoice_CandidateSelection'))
	CREATE UNIQUE INDEX IX_PICS_PI_Reg ON dbo.ProformaInvoice_CandidateSelection(ProformaInvoiceID, Registration_Number, Schedule_ID);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PICS_Schedule_Reg' AND object_id = OBJECT_ID('dbo.ProformaInvoice_CandidateSelection'))
	CREATE INDEX IX_PICS_Schedule_Reg ON dbo.ProformaInvoice_CandidateSelection(Schedule_ID, Registration_Number);

-- [PHASE 1 | ITEM A.4/A.5] One-call lock finalize proc (optional helper for service/API use).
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

-- [PHASE 1 | ITEM A.6/A.7] Prevent direct edit/delete of locked snapshot rows.
IF OBJECT_ID('dbo.trg_PICS_BlockLockedCandidateMutation', 'TR') IS NOT NULL
	DROP TRIGGER dbo.trg_PICS_BlockLockedCandidateMutation;
GO
CREATE TRIGGER dbo.trg_PICS_BlockLockedCandidateMutation
ON dbo.ProformaInvoice_CandidateSelection
INSTEAD OF DELETE, UPDATE
AS
BEGIN
	SET NOCOUNT ON;
	RAISERROR('Locked PI candidate selection cannot be modified.', 16, 1);
END
GO


/*-----------------------------*/
File --> BCASReconcillation.aspx
/*-----------------------------*/
-- UI-only file. No direct SQL object change required.


/*-----------------------------*/
File --> BCASReconcillation.aspx.cs
/*-----------------------------*/
-- [PHASE 1] Optional supporting index for locked-PI check in reconciliation flow.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Online_Transaction_ProformaInvoiceID' AND object_id = OBJECT_ID('dbo.Online_Transaction'))
	CREATE INDEX IX_Online_Transaction_ProformaInvoiceID ON dbo.Online_Transaction(ProformaInvoiceID, Transaction_id);

-- IMPORTANT: In procedure UpdateCandidatesPaymentStatus, ensure locked PI gate exists.
-- Add this guard near procedure start:
-- IF NOT EXISTS (
--     SELECT 1
--     FROM dbo.Online_Transaction ot
--     INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID
--     WHERE ot.Transaction_id = @TransactionID
--       AND ISNULL(pi.IsLocked, 0) = 1
-- )
-- BEGIN
--     SET @Responses = 'PI_NOT_LOCKED';
--     SET @Is_Settled = 0;
--     RETURN;
-- END


/*-----------------------------*/
File --> CourseWisePaymentDetails.aspx
/*-----------------------------*/
-- UI-only file. No direct SQL object change required.


/*-----------------------------*/
File --> CourseWisePaymentDetails.aspx.cs
/*-----------------------------*/
-- [PHASE 1] Optional supporting index for locked PI reads by payment details page.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Proforma_Invoice_IsLocked_ID' AND object_id = OBJECT_ID('dbo.Proforma_Invoice'))
	CREATE INDEX IX_Proforma_Invoice_IsLocked_ID ON dbo.Proforma_Invoice(IsLocked, ID, Schedule_ID);

-- If GetCourseWisePaymentDetails is used anywhere else, add this predicate in its main WHERE:
-- AND ISNULL(pi.IsLocked, 0) = 1


/*-----------------------------*/
File --> RepSuccessfullTransactionDetails.aspx
/*-----------------------------*/
-- UI-only file. No direct SQL object change required.


/*-----------------------------*/
File --> RepSuccessfullTransactionDetails.aspx.cs
/*-----------------------------*/
-- [PHASE 1] Report source SP must include only locked PI records.
-- Apply in dbo.repSuccessfullTransactionDetails main query:
-- INNER JOIN dbo.Proforma_Invoice pi ON ...
-- AND ISNULL(pi.IsLocked, 0) = 1


/*-----------------------------*/
File --> ScheduleOrgWiseCandidateDetails.aspx
/*-----------------------------*/
-- UI-only file. No direct SQL object change required.


/*-----------------------------*/
File --> ScheduleOrgWiseCandidateDetails.aspx.cs
/*-----------------------------*/
-- [PHASE 1] Candidate report source SP must include only locked PI records.
-- Apply in dbo.repCandidatesDataWithPayment main query:
-- INNER JOIN dbo.Proforma_Invoice pi ON ...
-- AND ISNULL(pi.IsLocked, 0) = 1

/*====================================================================
 END OF PHASE 1 SQL
====================================================================*/