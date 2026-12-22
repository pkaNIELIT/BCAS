using System;
using System.Collections;
using System.Configuration;
using System.Data;
using System.IO;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;
using System.Threading;
using BCASClassLibrary;
//using System.Transactions;
using System.Data.SqlClient;
using System.Text;
using System.Net;
using System.Data.OleDb;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

public partial class Forms_DetailsForms_BCASReconcillation : System.Web.UI.Page
{
    Int32 refundValidateRecordCount = 0;
    String BankReferenceNo = "";
    String RefundfileName;
    String txtFilePath;
    String TransactionDate = "";
    FileStream stream = null;
    StreamWriter writer = null;
    StringBuilder appIdList = new StringBuilder();
    StringBuilder appIdList1 = new StringBuilder();
    StringBuilder appIdList2 = new StringBuilder();
    StringBuilder appIdList3 = new StringBuilder();
    StringBuilder appIdList4 = new StringBuilder();
    StringBuilder appIdList5 = new StringBuilder();
    int NotValidateRecords = 0;
    TYP_BCAS_Approval objBCAS = new TYP_BCAS_Approval();
  
    protected void Page_Load(object sender, EventArgs e)
    {

        if (!IsPostBack)
        {
            if ((Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0))
            {
                HttpContext.Current.Response.Redirect("~/Home.aspx");
            }

            // [PHASE 2 | ITEM G] Upload file audit grid visible only for ADMIN/FINANCE.
            BindUploadedFilesGrid();
        }


    }    
    
    private void ShowMessage(int count)
    {

        StringBuilder sb = new StringBuilder();

        sb.Append("<script type = 'text/javascript'>");

        sb.Append("alert('");

        sb.Append(count.ToString());

        sb.Append(" records Updated.');");

        sb.Append("</script>");

        ClientScript.RegisterStartupScript(this.GetType(),

                        "script", sb.ToString());

    }
    private void ShowAlertMessage(string msg)
    {

        StringBuilder sb = new StringBuilder();

        sb.Append("<script type = 'text/javascript'>");

        sb.Append("alert('");

        sb.Append(msg);        

        sb.Append("</script>");

        ClientScript.RegisterStartupScript(this.GetType(),

                        "script", sb.ToString());

    }    
    private void BindGrid()
    {
                
        int scheduleID, Organisation;

       

        gvAll.Visible = true;

        //using (DataTable dt = objBCAS.getBCASApporvedCandidates())
        //{
            
        //    gvAll.DataSource = dt;
        //    gvAll.DataBind();
            
        //}


    }
    protected void btnCancel_Click(object sender, EventArgs e)
    {
        try
        {
           
            divValidateData.Visible = false;
        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }
    }
    protected void OnPaging(object sender, GridViewPageEventArgs e)
    {

        gvAll.PageIndex = e.NewPageIndex;        
        BindGrid();       
      
    }


    protected void btnUploadData_Click(object sender, EventArgs e)
    {
        lblerror.Text = string.Empty;
        divValidateData.Visible = false;
        btndownload.Visible = false;

        if (!flUpload.HasFile)
        {
            lblerror.Text = "Please select an Excel file.";
            return;
        }

        string ext = Path.GetExtension(flUpload.FileName);
        if (!string.Equals(ext, ".xls", StringComparison.OrdinalIgnoreCase) && !string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            lblerror.Text = "Please choose .XLS/.XLSX Excel file.";
            return;
        }

        // [PHASE 2 | ITEM B] File-size validation before processing.
        if (flUpload.PostedFile.ContentLength > (10 * 1024 * 1024))
        {
            lblerror.Text = "File size must be 10 MB or less.";
            return;
        }

        string uploadFolder = Server.MapPath("~/UploadReconcillation");
        string storedFileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + Path.GetFileName(flUpload.FileName);
        string savedPath = Path.Combine(uploadFolder, storedFileName);
        flUpload.SaveAs(savedPath);

        string excelConnectionString;
        if (string.Equals(ext, ".xls", StringComparison.OrdinalIgnoreCase))
        {
            excelConnectionString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0; data source={0}; Extended Properties=\"Excel 8.0;HDR=No;IMEX=1\";", savedPath);
        }
        else
        {
            excelConnectionString = string.Format("Provider=Microsoft.ACE.OLEDB.12.0;Data Source={0};Extended Properties=\"Excel 12.0 Xml;HDR=No;IMEX=1\";", savedPath);
        }

        int totalRows = 0;
        int successRows = 0;
        int failedRows = 0;
        int refundRows = 0;
        int duplicateRows = 0;
        int mismatchRows = 0;
        int unknownRows = 0;
        int alreadyReconciledRows = 0;
        string batchStatus = "COMPLETED";
        StringBuilder failedTransactions = new StringBuilder();

        int batchId = 0;
        string userId = Convert.ToString(Session["UserId"]);

        using (SqlConnection sqlConn = new SqlConnection(ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString))
        {
            sqlConn.Open();
            batchId = CreateBatchAuditRecord(sqlConn, storedFileName, savedPath, userId);

            try
            {
                using (OleDbConnection excelConn = new OleDbConnection(excelConnectionString))
                {
                    excelConn.Open();
                    string sheetName = string.Empty;
                    DataTable sheets = excelConn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                    foreach (DataRow sheet in sheets.Rows)
                    {
                        if (sheetName.Length == 0)
                        {
                            sheetName = Convert.ToString(sheet[2]).Replace("'", string.Empty);
                        }
                    }

                    if (sheetName != "PaymentRecords$")
                    {
                        throw new InvalidOperationException("Please upload only the PaymentRecords sheet.");
                    }

                    using (OleDbCommand command = new OleDbCommand("select * from [PaymentRecords$]", excelConn))
                    using (OleDbDataReader dr = command.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            if (Convert.ToString(dr[5]) == "" || Convert.ToString(dr[5]) == "BD Ref No")
                            {
                                continue;
                            }

                            totalRows++;

                            long transactionId;
                            double amount;
                            string referenceNo = Convert.ToString(dr[5]).Trim();
                            string transactionRaw = Convert.ToString(dr[7]).Trim();
                            if (transactionRaw.Contains("-") && transactionRaw.Length > 9)
                            {
                                transactionRaw = transactionRaw.Substring(9);
                            }

                            string status;
                            string statusReason;

                            if (!Int64.TryParse(transactionRaw, out transactionId))
                            {
                                status = "FAILED";
                                statusReason = "Invalid transaction ID format.";
                                failedRows++;
                                InsertBatchDetail(sqlConn, batchId, 0, referenceNo, 0, status, statusReason);
                                continue;
                            }

                            if (!Double.TryParse(Convert.ToString(dr[17]), out amount))
                            {
                                amount = 0;
                            }

                            if (!IsTransactionPresent(transactionId, sqlConn))
                            {
                                status = "UNKNOWN_TRANSACTION";
                                statusReason = "Transaction not found.";
                                unknownRows++;
                            }
                            else if (!IsLockedPITransaction(transactionId, sqlConn))
                            {
                                status = "FAILED";
                                statusReason = "PI is not locked for this transaction.";
                                failedRows++;
                            }
                            else if (IsAlreadyReconciled(transactionId, sqlConn))
                            {
                                status = "ALREADY_RECONCILED";
                                statusReason = "Transaction already reconciled earlier.";
                                alreadyReconciledRows++;
                            }
                            else
                            {
                                decimal expectedAmount = GetExpectedAmount(transactionId, sqlConn);
                                decimal incomingAmount = Convert.ToDecimal(amount);
                                if (expectedAmount > 0 && Math.Abs(expectedAmount - incomingAmount) > 0.01m)
                                {
                                    status = "AMOUNT_MISMATCH";
                                    statusReason = "Uploaded amount does not match transaction amount.";
                                    mismatchRows++;
                                }
                                else
                                {
                                    int records;
                                    string responseMessage;
                                    int isSettled;
                                    DateTime settledDate;

                                    using (SqlCommand cmd = new SqlCommand("UpdateCandidatesPaymentStatus", sqlConn))
                                    {
                                        cmd.CommandType = CommandType.StoredProcedure;
                                        cmd.Parameters.AddWithValue("@TransactionID", transactionId);
                                        cmd.Parameters.AddWithValue("@Filename", storedFileName);
                                        cmd.Parameters.Add("@Responses", SqlDbType.VarChar, 100).Direction = ParameterDirection.Output;
                                        cmd.Parameters.Add("@DOP", SqlDbType.Date).Direction = ParameterDirection.Output;
                                        cmd.Parameters.Add("@Is_Settled", SqlDbType.Int).Direction = ParameterDirection.Output;

                                        records = cmd.ExecuteNonQuery();
                                        responseMessage = Convert.ToString(cmd.Parameters["@Responses"].Value);
                                        settledDate = cmd.Parameters["@DOP"].Value == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(cmd.Parameters["@DOP"].Value);
                                        isSettled = cmd.Parameters["@Is_Settled"].Value == DBNull.Value ? 0 : Convert.ToInt32(cmd.Parameters["@Is_Settled"].Value);
                                    }

                                    status = BuildReconciliationStatus(records, responseMessage, isSettled);
                                    statusReason = responseMessage;

                                    if (status == "SUCCESSFUL")
                                    {
                                        successRows++;
                                    }
                                    else if (status == "DUPLICATE")
                                    {
                                        duplicateRows++;
                                    }
                                    else if (status == "REFUND")
                                    {
                                        refundRows++;
                                    }
                                    else if (status == "ALREADY_RECONCILED")
                                    {
                                        alreadyReconciledRows++;
                                    }
                                    else if (status == "AMOUNT_MISMATCH")
                                    {
                                        mismatchRows++;
                                    }
                                    else if (status == "UNKNOWN_TRANSACTION")
                                    {
                                        unknownRows++;
                                    }
                                    else
                                    {
                                        failedRows++;
                                        failedTransactions.Append(transactionId.ToString()).Append(",");
                                    }
                                }
                            }

                            InsertBatchDetail(sqlConn, batchId, transactionId, referenceNo, Convert.ToDecimal(amount), status, statusReason);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                batchStatus = "FAILED";
                lblerror.Text = ex.Message;
            }

            UpdateBatchAuditRecord(sqlConn, batchId, batchStatus, totalRows, successRows, failedRows, duplicateRows, refundRows, mismatchRows, unknownRows, alreadyReconciledRows);
        }

        lblTotalRecords.Text = totalRows.ToString();
        lblValidateRecords.Text = successRows.ToString();
        lblFailedRecords.Text = failedRows.ToString() + (failedTransactions.Length > 0 ? WebUtility.HtmlDecode("<br/>") + failedTransactions.ToString().TrimEnd(',') : string.Empty);
        lblRefundRecords.Text = refundRows.ToString();
        lblDuplicateRecords.Text = duplicateRows.ToString();
        lblAmountMismatchRecords.Text = mismatchRows.ToString();
        lblUnknownTxnRecords.Text = unknownRows.ToString();
        lblAlreadyReconciledRecords.Text = alreadyReconciledRows.ToString();
        divValidateData.Visible = true;

        // [PHASE 2] Duplicate/refund handling is only flagged in this phase; no refund file is generated here.
        btndownload.Visible = false;

        BindUploadedFilesGrid();
    }

    public static Boolean IsNumeric(String value)
    {
        try
        {
            Regex regex = new Regex(@"^[-+]?[0-9]*\.?[0-9]+$");
            return regex.IsMatch(value.Trim());
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    
   

   
    protected void btndownload_Click(object sender, EventArgs e)
    {
        // [PHASE 2] Refund output file is intentionally disabled in this phase.
        lblerror.Text = "Refund file generation is kept on hold in this phase. Rows are only flagged.";
        btndownload.Visible = false;
    }

    protected void btnDownloadSample_Click(object sender, EventArgs e)
    {
        string fileName = "BCAS_PaymentRecords_Sample.xls";
        Response.Clear();
        Response.Buffer = true;
        Response.ContentType = "application/vnd.ms-excel";
        Response.AddHeader("content-disposition", "attachment;filename=" + fileName);
        Response.ContentEncoding = Encoding.UTF8;
        Response.Write(BuildSamplePaymentRecordsWorkbookXml());
        Response.Flush();
        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    private string BuildSamplePaymentRecordsWorkbookXml()
    {
        string[] headers = new string[]
        {
            "Biller Name", "Debit Type", "Narration", "Pay Mode", "Product Code", "BD Ref No", "OurID", "Transaction ID", "Ref 2", "Ref 3", "Ref 4", "Created On", "Gross Amount (Rs.Ps)", "Charges (Rs.Ps)", "Service Tax (Rs.Ps)", "Surcharge (Rs.Ps)", "TDS (Rs.Ps)", "Amount"
        };

        string[][] rows = new string[][]
        {
            new string[] { "NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD5IR714Q5O94", "8383440", "20251209-10220990", "100039", "BCAS01", "100039", "09/12/2025", "14160.00", "0.00", "0.00", "0.00", "0.00", "14160.00" },
            new string[] { "NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD51Q214QASPH", "8383867", "20251209-10220991", "100054", "BCAS01", "100054", "09/12/2025", "2655.00", "0.00", "0.00", "0.00", "0.00", "2655.00" },
            new string[] { "NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD52R314QBX9M", "8384001", "20251210-10221002", "100055", "BCAS01", "100055", "10/12/2025", "5000.00", "0.00", "0.00", "0.00", "0.00", "5000.00" }
        };

        StringBuilder sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\"?>");
        sb.Append("<?mso-application progid=\"Excel.Sheet\"?>");
        sb.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" ");
        sb.Append("xmlns:o=\"urn:schemas-microsoft-com:office:office\" ");
        sb.Append("xmlns:x=\"urn:schemas-microsoft-com:office:excel\" ");
        sb.Append("xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        sb.Append("<Styles>");
        sb.Append("<Style ss:ID=\"Header\"><Font ss:Bold=\"1\"/><Interior ss:Color=\"#D9E1F2\" ss:Pattern=\"Solid\"/></Style>");
        sb.Append("</Styles>");
        sb.Append("<Worksheet ss:Name=\"PaymentRecords\">");
        sb.Append("<Table>");

        sb.Append("<Row>");
        foreach (string header in headers)
        {
            AppendSpreadsheetCell(sb, header, "String", "Header");
        }
        sb.Append("</Row>");

        foreach (string[] row in rows)
        {
            sb.Append("<Row>");
            for (int i = 0; i < row.Length; i++)
            {
                AppendSpreadsheetCell(sb, row[i], i == 17 ? "Number" : "String", null);
            }
            sb.Append("</Row>");
        }

        sb.Append("</Table>");
        sb.Append("</Worksheet>");
        sb.Append("</Workbook>");

        return sb.ToString();
    }

    private static void AppendSpreadsheetCell(StringBuilder sb, string value, string dataType, string styleId)
    {
        if (!string.IsNullOrEmpty(styleId))
        {
            sb.Append("<Cell ss:StyleID=\"").Append(styleId).Append("\">");
        }
        else
        {
            sb.Append("<Cell>");
        }

        sb.Append("<Data ss:Type=\"").Append(dataType).Append("\">");
        sb.Append(System.Security.SecurityElement.Escape(value ?? string.Empty));
        sb.Append("</Data>");
        sb.Append("</Cell>");
    }

    protected void gvUploadedFiles_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvUploadedFiles.PageIndex = e.NewPageIndex;
        BindUploadedFilesGrid();
    }

    protected void gvUploadedFiles_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "DownloadOriginal")
        {
            return;
        }

        if (!IsAdminOrFinanceUser())
        {
            lblerror.Text = "You are not authorised to download reconciliation files.";
            return;
        }

        int batchId;
        if (!Int32.TryParse(Convert.ToString(e.CommandArgument), out batchId))
        {
            lblerror.Text = "Invalid batch selected.";
            return;
        }

        using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString))
        using (SqlCommand cmd = new SqlCommand("SELECT UploadedFileName, StoredFilePath FROM dbo.PaymentReconciliationBatch WHERE BatchID = @BatchID", con))
        {
            cmd.Parameters.Add("@BatchID", SqlDbType.Int).Value = batchId;
            con.Open();
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                if (!reader.Read())
                {
                    lblerror.Text = "Batch not found.";
                    return;
                }

                string fileName = Convert.ToString(reader[0]);
                string filePath = Convert.ToString(reader[1]);
                if (filePath.Length == 0 || !File.Exists(filePath))
                {
                    lblerror.Text = "Source file is not available on the server.";
                    return;
                }

                Response.Clear();
                Response.AddHeader("content-disposition", "attachment;filename=" + fileName);
                Response.ContentType = "application/octet-stream";
                Response.WriteFile(filePath);
                Response.End();
            }
        }
    }

    private void BindUploadedFilesGrid()
    {
        bool canView = IsAdminOrFinanceUser();
        pnlUploadedFiles.Visible = canView;
        if (!canView)
        {
            return;
        }

        using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString))
        using (SqlCommand cmd = new SqlCommand(@"
IF OBJECT_ID('dbo.PaymentReconciliationBatch', 'U') IS NULL
BEGIN
    SELECT TOP (0)
        CAST(0 AS INT) AS BatchID,
        CAST('' AS VARCHAR(255)) AS UploadedFileName,
        GETDATE() AS UploadedAt,
        CAST('' AS VARCHAR(100)) AS UploadedBy,
        CAST('' AS VARCHAR(50)) AS BatchStatus,
        CAST(0 AS INT) AS TotalRows,
        CAST(0 AS INT) AS SuccessfulRows,
        CAST(0 AS INT) AS FailedRows,
        CAST(0 AS INT) AS DuplicateRows,
        CAST(0 AS INT) AS RefundRows,
        CAST(0 AS INT) AS AmountMismatchRows;
END
ELSE
BEGIN
    SELECT TOP (100)
        BatchID,
        UploadedFileName,
        UploadedAt,
        UploadedBy,
        BatchStatus,
        TotalRows,
        SuccessfulRows,
        FailedRows,
        DuplicateRows,
        RefundRows,
        AmountMismatchRows
    FROM dbo.PaymentReconciliationBatch
    ORDER BY BatchID DESC;
END", con))
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            DataTable dt = new DataTable();
            da.Fill(dt);
            gvUploadedFiles.DataSource = dt;
            gvUploadedFiles.DataBind();
        }
    }

    private bool IsAdminOrFinanceUser()
    {
        string[] roles = Roles.GetRolesForUser();
        return roles.Any(r => r.Equals("ADMIN", StringComparison.OrdinalIgnoreCase) || r.IndexOf("FINANCE", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private int CreateBatchAuditRecord(SqlConnection con, string fileName, string filePath, string uploadedBy)
    {
        using (SqlCommand cmd = new SqlCommand(@"
IF OBJECT_ID('dbo.PaymentReconciliationBatch', 'U') IS NULL
BEGIN
    SELECT CAST(0 AS INT);
END
ELSE
BEGIN
    INSERT INTO dbo.PaymentReconciliationBatch
    (
        UploadedFileName,
        StoredFilePath,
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
    )
    VALUES
    (
        @UploadedFileName,
        @StoredFilePath,
        GETDATE(),
        @UploadedBy,
        'IN_PROGRESS',
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0
    );
    SELECT CAST(SCOPE_IDENTITY() AS INT);
END", con))
        {
            cmd.Parameters.Add("@UploadedFileName", SqlDbType.VarChar, 255).Value = fileName;
            cmd.Parameters.Add("@StoredFilePath", SqlDbType.VarChar, 500).Value = filePath;
            cmd.Parameters.Add("@UploadedBy", SqlDbType.VarChar, 100).Value = uploadedBy;
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    private void UpdateBatchAuditRecord(SqlConnection con, int batchId, string batchStatus, int totalRows, int successRows, int failedRows, int duplicateRows, int refundRows, int mismatchRows, int unknownRows, int alreadyReconciledRows)
    {
        if (batchId <= 0)
        {
            return;
        }

        using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.PaymentReconciliationBatch
SET BatchStatus = @BatchStatus,
    ProcessedAt = GETDATE(),
    TotalRows = @TotalRows,
    SuccessfulRows = @SuccessfulRows,
    FailedRows = @FailedRows,
    DuplicateRows = @DuplicateRows,
    RefundRows = @RefundRows,
    AmountMismatchRows = @AmountMismatchRows,
    UnknownRows = @UnknownRows,
    AlreadyReconciledRows = @AlreadyReconciledRows
WHERE BatchID = @BatchID", con))
        {
            cmd.Parameters.Add("@BatchID", SqlDbType.Int).Value = batchId;
            cmd.Parameters.Add("@BatchStatus", SqlDbType.VarChar, 50).Value = batchStatus;
            cmd.Parameters.Add("@TotalRows", SqlDbType.Int).Value = totalRows;
            cmd.Parameters.Add("@SuccessfulRows", SqlDbType.Int).Value = successRows;
            cmd.Parameters.Add("@FailedRows", SqlDbType.Int).Value = failedRows;
            cmd.Parameters.Add("@DuplicateRows", SqlDbType.Int).Value = duplicateRows;
            cmd.Parameters.Add("@RefundRows", SqlDbType.Int).Value = refundRows;
            cmd.Parameters.Add("@AmountMismatchRows", SqlDbType.Int).Value = mismatchRows;
            cmd.Parameters.Add("@UnknownRows", SqlDbType.Int).Value = unknownRows;
            cmd.Parameters.Add("@AlreadyReconciledRows", SqlDbType.Int).Value = alreadyReconciledRows;
            cmd.ExecuteNonQuery();
        }
    }

    private void InsertBatchDetail(SqlConnection con, int batchId, long transactionId, string referenceNo, decimal amount, string status, string reason)
    {
        if (batchId <= 0)
        {
            return;
        }

        using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.PaymentReconciliationDetail
(
    BatchID,
    TransactionID,
    ReferenceNo,
    Amount,
    ReconciliationStatus,
    StatusReason,
    CreatedAt
)
VALUES
(
    @BatchID,
    @TransactionID,
    @ReferenceNo,
    @Amount,
    @ReconciliationStatus,
    @StatusReason,
    GETDATE()
)", con))
        {
            cmd.Parameters.Add("@BatchID", SqlDbType.Int).Value = batchId;
            cmd.Parameters.Add("@TransactionID", SqlDbType.BigInt).Value = transactionId;
            cmd.Parameters.Add("@ReferenceNo", SqlDbType.VarChar, 100).Value = referenceNo;
            cmd.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amount;
            cmd.Parameters.Add("@ReconciliationStatus", SqlDbType.VarChar, 50).Value = status;
            cmd.Parameters.Add("@StatusReason", SqlDbType.VarChar, 500).Value = reason;
            cmd.ExecuteNonQuery();
        }
    }

    private string BuildReconciliationStatus(int recordsAffected, string responseMessage, int isSettled)
    {
        if (recordsAffected >= 1)
        {
            return "SUCCESSFUL";
        }

        string response = Convert.ToString(responseMessage).ToUpperInvariant();

        if (response.Contains("DUPLICATE"))
        {
            return "DUPLICATE";
        }

        if (response.Contains("REFUND") || response.Contains("CHARGEBACK"))
        {
            return "REFUND";
        }

        if (response.Contains("MISMATCH"))
        {
            return "AMOUNT_MISMATCH";
        }

        if (response.Contains("ALREADY") || isSettled == 1)
        {
            return "ALREADY_RECONCILED";
        }

        if (response.Contains("NOT FOUND") || response.Contains("UNKNOWN"))
        {
            return "UNKNOWN_TRANSACTION";
        }

        return "FAILED";
    }

    private static bool IsTransactionPresent(long transactionId, SqlConnection conn)
    {
        using (SqlCommand cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Online_Transaction WHERE Transaction_id = @TransactionID", conn))
        {
            cmd.Parameters.AddWithValue("@TransactionID", transactionId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    private static bool IsAlreadyReconciled(long transactionId, SqlConnection conn)
    {
        using (SqlCommand cmd = new SqlCommand(@"
SELECT COUNT(1)
FROM dbo.PaymentReconciliationDetail
WHERE TransactionID = @TransactionID
  AND ReconciliationStatus = 'SUCCESSFUL'", conn))
        {
            cmd.Parameters.AddWithValue("@TransactionID", transactionId);
            try
            {
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
            catch
            {
                return false;
            }
        }
    }

    private static decimal GetExpectedAmount(long transactionId, SqlConnection conn)
    {
        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(Amount_Recieved, 0) FROM dbo.Online_Transaction WHERE Transaction_id = @TransactionID", conn))
        {
            cmd.Parameters.AddWithValue("@TransactionID", transactionId);
            object value = cmd.ExecuteScalar();
            if (value == null || value == DBNull.Value)
            {
                return 0;
            }

            return Convert.ToDecimal(value);
        }
    }

    private static bool IsLockedPITransaction(long transactionId, SqlConnection conn)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT COUNT(1)
            FROM dbo.Online_Transaction ot
            INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = ot.ProformaInvoiceID
            WHERE ot.Transaction_id = @TransactionID
              AND ISNULL(pi.IsLocked, 0) = 1", conn))
        {
            cmd.Parameters.AddWithValue("@TransactionID", transactionId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }
}
