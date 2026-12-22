using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using BCASClassLibrary;

public partial class Forms_DetailsForms_BCAS_ProformaInvoice : System.Web.UI.Page
{
    private readonly TYP_BCAS_Approval objBCAS = new TYP_BCAS_Approval();
    private long DemandNoteId = 0;
    private DateTime LastDate = DateTime.Today.AddDays(-2);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            if (Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0)
            {
                HttpContext.Current.Response.Redirect("~/Home.aspx");
                return;
            }

            BindSchedulesAndOrganisations();
            gvAll.Visible = false;
        }
    }

    private void BindSchedulesAndOrganisations()
    {
        using (DataSet dtOrg = TYP_PAYEE_ORGANISATION_MASTER.GetAllPayee_Organisation_Master())
        {
            if (dtOrg.Tables.Count > 0 && dtOrg.Tables[0].Rows.Count > 0)
            {
                ddlBillerOrganisation.DataSource = dtOrg;
                ddlBillerOrganisation.DataValueField = "Payee_Organisation_Code";
                ddlBillerOrganisation.DataTextField = "Payee_Organisation_Name";
                ddlBillerOrganisation.DataBind();
            }
        }

        string userOrg = Convert.ToString(Session["UserOrg"]).Trim();
        if (userOrg != "0" && ddlBillerOrganisation.Items.FindByValue(userOrg) != null)
        {
            ddlBillerOrganisation.SelectedValue = userOrg;
            ddlBillerOrganisation.Enabled = false;
        }
        else
        {
            ddlBillerOrganisation.Enabled = true;
            lblerror.Text = "Please select Payee Organisation.";
        }

        BindCourseSchedules();

        using (DataTable dtOrg = objBCAS.getGetAllOrganisation())
        {
            if (dtOrg.Rows.Count > 0)
            {
                ddlOrganisation.DataSource = dtOrg;
                ddlOrganisation.DataValueField = "Organisation_Code";
                ddlOrganisation.DataTextField = "Organisation_Name";
                ddlOrganisation.DataBind();
            }
        }
    }

    private void BindCourseSchedules()
    {
        ddlSchedule.Items.Clear();
        ddlSchedule.Items.Add(new ListItem("-Select Course Schedule-", "0"));

        int payeeOrganisation;
        if (!Int32.TryParse(ddlBillerOrganisation.SelectedValue, out payeeOrganisation) || payeeOrganisation <= 0)
        {
            ddlSchedule.Enabled = false;
            return;
        }

        ddlSchedule.Enabled = true;

        using (DataTable dt = objBCAS.getBCASCourseSchedule())
        {
            if (dt.Rows.Count > 0)
            {
                ddlSchedule.DataSource = dt;
                ddlSchedule.DataTextField = "Course_Schedule";
                ddlSchedule.DataValueField = "Schedule_ID";
                ddlSchedule.DataBind();
            }
        }

        ddlSchedule.SelectedValue = "0";
    }

    private void ShowMessage(int count)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("<script type='text/javascript'>");
        sb.Append("alert('");
        sb.Append(count.ToString());
        sb.Append(" records demand note generated and locked.');");
        sb.Append("</script>");
        ClientScript.RegisterStartupScript(this.GetType(), "script", sb.ToString());
    }

    private void BindGrid()
    {
        int scheduleID = Convert.ToInt32(ddlSchedule.SelectedValue);
        int organisation = Convert.ToInt32(ddlBillerOrganisation.SelectedValue);

        if (scheduleID <= 0)
        {
            gvAll.Visible = false;
            return;
        }

        // Do not list candidates of all organisations when no payee is selected.
        if (organisation <= 0)
        {
            gvAll.Visible = false;
            lblerror.Text = "Please select Payee Organisation.";
            return;
        }

        gvAll.Visible = true;

        DataTable dt;
        using (DataTable basic = objBCAS.getBCASApporvedCandidates(scheduleID, organisation))
        {
            dt = basic.Copy();
        }

        EnsurePhase1Columns(dt);
        AppendScreenerRows(dt, scheduleID, organisation);
        RemoveDuplicateRegistrations(dt);

        Dictionary<int, string> lockedCandidates = GetLockedCandidateMap(scheduleID);

        foreach (DataRow row in dt.Rows)
        {
            int registrationNo = Convert.ToInt32(row["Registration_Number"]);
            string lockStatus = string.Empty;

            if (lockedCandidates.ContainsKey(registrationNo))
            {
                lockStatus = lockedCandidates[registrationNo];
            }
            else if (row.Table.Columns.Contains("Demand_Note_ID") && row["Demand_Note_ID"] != DBNull.Value && Convert.ToInt64(row["Demand_Note_ID"]) > 0)
            {
                lockStatus = "ALREADY TAGGED TO DN " + Convert.ToString(row["Demand_Note_ID"]);
            }

            row["PI_Lock_Status"] = lockStatus;
            row["IsSelectable"] = lockStatus.Length == 0 ? 1 : 0;
        }

        gvAll.DataSource = dt;
        gvAll.DataBind();
    }

    private static void EnsurePhase1Columns(DataTable table)
    {
        if (!table.Columns.Contains("PI_Lock_Status"))
        {
            table.Columns.Add("PI_Lock_Status", typeof(string));
        }

        if (!table.Columns.Contains("IsSelectable"))
        {
            table.Columns.Add("IsSelectable", typeof(int));
        }
    }

    private void AppendScreenerRows(DataTable dt, int scheduleID, int organisation)
    {
        HashSet<int> existing = new HashSet<int>();
        foreach (DataRow row in dt.Rows)
        {
            existing.Add(Convert.ToInt32(row["Registration_Number"]));
        }

        string conStr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
        using (SqlConnection con = new SqlConnection(conStr))
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT
                nfc.Registration_No                 AS Registration_Number,
                crs.Candidate_Name,
                crs.Sex_Code,
                ISNULL(dm.Description, '')          AS Designation,
                ISNULL(qm.Description, '')          AS Qualification,
                CONVERT(varchar(20), crs.DOB, 103) AS DOB,
                crs.Mobile_No,
                nfc.BCAS_Approval_Status,
                ISNULL(som.Organisation_Name, '')   AS Organisation_Name,
                nfc.Schedule_ID,
                nfc.Demand_Note_ID
            FROM NOMINATIONS_FOR_COURSES nfc
            INNER JOIN Candidate_Registration_Screeners crs
                    ON crs.Registration_Number = nfc.Registration_No
            LEFT JOIN Designation_Master dm
                    ON dm.Designation_Code = crs.Designation_Code
            LEFT JOIN Qualification_Master qm
                    ON qm.Qualification_Code = crs.Educational_Qualification_Code
            LEFT JOIN Sponsoring_Organisation_Master som
                    ON som.Organisation_Code = crs.Organisation_Code
            WHERE nfc.Schedule_ID = @Schedule_ID
              AND (@Organisation_Code = 0 OR crs.BillerOrganisation_Code = @Organisation_Code)
              AND nfc.BCAS_Approval_Status = 'Y'", con))
        {
            cmd.Parameters.AddWithValue("@Schedule_ID", scheduleID);
            cmd.Parameters.AddWithValue("@Organisation_Code", organisation);
            con.Open();

            DataTable screeners = new DataTable();
            new SqlDataAdapter(cmd).Fill(screeners);
            foreach (DataRow row in screeners.Rows)
            {
                int regNo = Convert.ToInt32(row["Registration_Number"]);
                if (!existing.Contains(regNo))
                {
                    DataRow added = dt.NewRow();
                    foreach (DataColumn column in dt.Columns)
                    {
                        if (screeners.Columns.Contains(column.ColumnName))
                        {
                            added[column.ColumnName] = row[column.ColumnName];
                        }
                    }

                    if (added["Demand_Note_ID"] == DBNull.Value)
                    {
                        added["Demand_Note_ID"] = 0;
                    }

                    dt.Rows.Add(added);
                    existing.Add(regNo);
                }
            }
        }
    }

    private static void RemoveDuplicateRegistrations(DataTable dt)
    {
        HashSet<int> seen = new HashSet<int>();
        List<DataRow> duplicates = new List<DataRow>();

        foreach (DataRow row in dt.Rows)
        {
            int regNo = Convert.ToInt32(row["Registration_Number"]);
            if (!seen.Add(regNo))
            {
                duplicates.Add(row);
            }
        }

        foreach (DataRow row in duplicates)
        {
            dt.Rows.Remove(row);
        }
    }

    private Dictionary<int, string> GetLockedCandidateMap(int scheduleId)
    {
        Dictionary<int, string> map = new Dictionary<int, string>();
        string conStr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;

        using (SqlConnection con = new SqlConnection(conStr))
        {
            con.Open();
            if (!IsProformaInvoiceCandidateSelectionTableAvailable(con, null))
            {
                lblerror.Text = GetMissingSelectionTableMessage();
                return map;
            }

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT sel.Registration_Number,
                       ISNULL(pi.ProformaInvoiceNo, CAST(pi.ID AS VARCHAR(50))) AS PINumber
                FROM dbo.ProformaInvoice_CandidateSelection sel
                INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = sel.ProformaInvoiceID
                WHERE sel.Schedule_ID = @Schedule_ID
                  AND ISNULL(pi.IsLocked, 0) = 1", con))
            {
                cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int regNo = Convert.ToInt32(reader[0]);
                        string piNo = Convert.ToString(reader[1]);
                        map[regNo] = "LOCKED - PI " + piNo;
                    }
                }
            }
        }

        return map;
    }

    protected void OnPaging(object sender, GridViewPageEventArgs e)
    {
        gvAll.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    protected void gvAll_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
        {
            return;
        }

        DataRowView dataRow = e.Row.DataItem as DataRowView;
        if (dataRow == null)
        {
            return;
        }

        bool selectable = Convert.ToInt32(dataRow["IsSelectable"]) == 1;
        CheckBox chk = e.Row.FindControl("chk") as CheckBox;
        if (chk != null)
        {
            chk.Enabled = selectable;
            chk.Checked = false;
            if (!selectable)
            {
                chk.ToolTip = Convert.ToString(dataRow["PI_Lock_Status"]);
            }
        }
    }

    protected void btnUpdateStatus_Click(object sender, EventArgs e)
    {
        lblerror.Text = string.Empty;

        if (ddlSchedule.SelectedValue == "0")
        {
            ShowAlertMessage("Please select Course Schedule.");
            lblerror.Text = "Please select Course Schedule.";
            return;
        }

        if (ddlBillerOrganisation.SelectedValue == "0")
        {
            ShowAlertMessage("Please select Biller Organisation.");
            lblerror.Text = "Please select Biller Organisation.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ddlPaymentMode.SelectedValue))
        {
            ShowAlertMessage("Please select Payment Mode.");
            lblerror.Text = "Please select Payment Mode.";
            return;
        }

        List<int> selectedRegistrations = GetSelectedRegistrationsFromGrid();
        if (selectedRegistrations.Count == 0)
        {
            ShowAlertMessage("No candidates selected for PI generation.");
            lblerror.Text = "No candidates selected for PI generation.";
            return;
        }

        int scheduleId = Convert.ToInt32(ddlSchedule.SelectedValue);
        int billerOrgCode = Convert.ToInt32(ddlBillerOrganisation.SelectedValue);
        int sponsoringOrgCode = 0;
        Int32.TryParse(ddlOrganisation.SelectedValue, out sponsoringOrgCode);

        string validationError = ValidateSelectionAgainstServer(scheduleId, billerOrgCode, selectedRegistrations);
        if (validationError.Length > 0)
        {
            ShowAlertMessage(validationError);
            lblerror.Text = validationError;
            BindGrid();
            return;
        }

        string constr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
        using (SqlConnection conn = new SqlConnection(constr))
        {
            conn.Open();
            using (SqlTransaction trans = conn.BeginTransaction())
            {
                try
                {
                    PaymentLastDate(scheduleId, trans, conn);
                    if (LastDate < DateTime.Today)
                    {
                        throw new InvalidOperationException("Last Date is Over.");
                    }

                    // [PHASE 1 | ITEM A.4/A.5] Demand note + candidate updates + snapshot + lock in one SQL transaction.
                    GenerateDemandNote(scheduleId, selectedRegistrations.Count, "BCAS01", trans, conn);

                    foreach (int registration in selectedRegistrations)
                    {
                        UpdateCanData(registration, scheduleId, DemandNoteId, trans, conn);
                    }

                    FinalizeProformaInvoiceLock(scheduleId, billerOrgCode, sponsoringOrgCode, selectedRegistrations, ddlPaymentMode.SelectedValue.Trim(), trans, conn);

                    trans.Commit();
                    ShowMessage(selectedRegistrations.Count);
                    BindGrid();
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    ShowAlertMessage(ex.Message);
                    lblerror.Text = ex.Message;
                }
            }
        }
    }

    private List<int> GetSelectedRegistrationsFromGrid()
    {
        List<int> selected = new List<int>();
        for (int i = 0; i < gvAll.Rows.Count; i++)
        {
            GridViewRow row = gvAll.Rows[i];
            CheckBox chk = row.FindControl("chk") as CheckBox;
            if (chk == null || !chk.Checked || !chk.Enabled)
            {
                continue;
            }

            int registration = Convert.ToInt32(gvAll.DataKeys[i].Values["Registration_Number"]);
            if (!selected.Contains(registration))
            {
                selected.Add(registration);
            }
        }
        return selected;
    }

    private string ValidateSelectionAgainstServer(int scheduleId, int billerOrgCode, List<int> selectedRegistrations)
    {
        string constr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
        using (SqlConnection conn = new SqlConnection(constr))
        {
            conn.Open();

            HashSet<int> eligible = new HashSet<int>();
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT DISTINCT CAST(nfc.Registration_No AS INT) AS Registration_Number
                FROM dbo.NOMINATIONS_FOR_COURSES nfc
                LEFT JOIN dbo.Candidate_Registration cr
                    ON cr.Registration_Number = nfc.Registration_No
                LEFT JOIN dbo.Candidate_Registration_Screeners crs
                    ON crs.Registration_Number = nfc.Registration_No
                WHERE nfc.Schedule_ID = @Schedule_ID
                  AND nfc.BCAS_Approval_Status = 'Y'
                  AND (@OrgCode = 0 OR ISNULL(cr.BillerOrganisation_Code, crs.BillerOrganisation_Code) = @OrgCode)", conn))
            {
                cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
                cmd.Parameters.AddWithValue("@OrgCode", billerOrgCode);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        eligible.Add(Convert.ToInt32(reader[0]));
                    }
                }
            }

            foreach (int registration in selectedRegistrations)
            {
                if (!eligible.Contains(registration))
                {
                    return "Candidate " + registration + " is not eligible for the selected schedule/organisation.";
                }
            }

            if (!IsProformaInvoiceCandidateSelectionTableAvailable(conn, null))
            {
                return GetMissingSelectionTableMessage();
            }

            List<SqlParameter> parameters = new List<SqlParameter>();
            string inClause = BuildInClause(selectedRegistrations, "@reg", parameters);

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 1 sel.Registration_Number,
                             ISNULL(pi.ProformaInvoiceNo, CAST(pi.ID AS VARCHAR(50))) AS PI_No
                FROM dbo.ProformaInvoice_CandidateSelection sel
                INNER JOIN dbo.Proforma_Invoice pi ON pi.ID = sel.ProformaInvoiceID
                WHERE sel.Schedule_ID = @Schedule_ID
                  AND ISNULL(pi.IsLocked, 0) = 1
                  AND sel.Registration_Number IN (" + inClause + ")", conn))
            {
                cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
                foreach (SqlParameter parameter in parameters)
                {
                    cmd.Parameters.Add(parameter);
                }

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return "Candidate " + Convert.ToString(reader["Registration_Number"]) + " is already locked in PI " + Convert.ToString(reader["PI_No"]) + ".";
                    }
                }
            }
        }

        return string.Empty;
    }

    private static string BuildInClause(IList<int> values, string parameterPrefix, List<SqlParameter> parameters)
    {
        StringBuilder clause = new StringBuilder();

        for (int i = 0; i < values.Count; i++)
        {
            if (i > 0)
            {
                clause.Append(",");
            }

            string parameterName = parameterPrefix + i;
            clause.Append(parameterName);
            parameters.Add(new SqlParameter(parameterName, SqlDbType.Int) { Value = values[i] });
        }

        return clause.ToString();
    }

    private void FinalizeProformaInvoiceLock(int scheduleId, int billerOrgCode, int sponsoringOrgCode, List<int> registrations, string paymentMode, SqlTransaction trans, SqlConnection conn)
    {
        EnsureProformaInvoiceCandidateSelectionTable(conn, trans);

        long proformaInvoiceId = GetProformaInvoiceIdForDemandNote(scheduleId, billerOrgCode, trans, conn);

        if (proformaInvoiceId == 0)
        {
            // Some DB setups create demand note first and PI row through GenerateProformaInvoice.
            EnsureProformaInvoiceGenerated(scheduleId, billerOrgCode, sponsoringOrgCode, trans, conn);
            proformaInvoiceId = GetProformaInvoiceIdForDemandNote(scheduleId, billerOrgCode, trans, conn);
        }

        if (proformaInvoiceId == 0)
        {
            throw new InvalidOperationException("Generated PI record was not found for locking. Please verify GenerateProformaInvoice procedure output for this demand note.");
        }

        string currentUser = Convert.ToString(Session["UserId"]);

        using (SqlCommand cmd = new SqlCommand(@"
            UPDATE dbo.Proforma_Invoice
               SET PaymentMode = @PaymentMode,
                   IsLocked = 1,
                   LockedAt = GETDATE(),
                   LockedBy = @LockedBy,
                   PIStatus = 'LOCKED'
             WHERE ID = @PI_ID", conn, trans))
        {
            cmd.Parameters.AddWithValue("@PaymentMode", paymentMode);
            cmd.Parameters.AddWithValue("@LockedBy", currentUser);
            cmd.Parameters.AddWithValue("@PI_ID", proformaInvoiceId);
            int affected = cmd.ExecuteNonQuery();
            if (affected <= 0)
            {
                throw new InvalidOperationException("PI lock update failed for PI ID " + proformaInvoiceId + ".");
            }
        }

        foreach (int registration in registrations)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                IF NOT EXISTS (
                    SELECT 1
                    FROM dbo.ProformaInvoice_CandidateSelection
                    WHERE ProformaInvoiceID = @PI_ID
                      AND Registration_Number = @Registration_Number
                      AND Schedule_ID = @Schedule_ID)
                BEGIN
                    INSERT INTO dbo.ProformaInvoice_CandidateSelection
                    (
                        ProformaInvoiceID,
                        Schedule_ID,
                        Registration_Number,
                        Candidate_Type,
                        Organisation_Code,
                        CreatedAt,
                        CreatedBy,
                        UpdatedAt,
                        UpdatedBy
                    )
                    VALUES
                    (
                        @PI_ID,
                        @Schedule_ID,
                        @Registration_Number,
                        CASE WHEN EXISTS (SELECT 1 FROM dbo.Candidate_Registration_Screeners WHERE Registration_Number = @Registration_Number)
                             THEN 'SCREENER' ELSE 'AVSEC' END,
                        @Organisation_Code,
                        GETDATE(),
                        @UpdatedBy,
                        GETDATE(),
                        @UpdatedBy
                    )
                END", conn, trans))
            {
                cmd.Parameters.AddWithValue("@PI_ID", proformaInvoiceId);
                cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
                cmd.Parameters.AddWithValue("@Registration_Number", registration);
                cmd.Parameters.AddWithValue("@Organisation_Code", billerOrgCode);
                cmd.Parameters.AddWithValue("@UpdatedBy", currentUser);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private long GetProformaInvoiceIdForDemandNote(int scheduleId, int billerOrgCode, SqlTransaction trans, SqlConnection conn)
    {
        // Primary match: DemandNote + Schedule.
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT TOP 1 ID
            FROM dbo.Proforma_Invoice
            WHERE DemandNoteId = @DemandNoteId
              AND Schedule_ID = @Schedule_ID
            ORDER BY ID DESC", conn, trans))
        {
            cmd.Parameters.AddWithValue("@DemandNoteId", DemandNoteId);
            cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
            object idValue = cmd.ExecuteScalar();
            if (idValue != null && idValue != DBNull.Value)
            {
                return Convert.ToInt64(idValue);
            }
        }

        // Fallback: latest unlocked PI for same schedule + payee in current flow.
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT TOP 1 ID
            FROM dbo.Proforma_Invoice
            WHERE Schedule_ID = @Schedule_ID
              AND ISNULL(Payee_OrgCode, 0) = @Payee_OrgCode
              AND ISNULL(IsLocked, 0) = 0
              AND ISNULL(PIStatus, 'GENERATED') IN ('DRAFT', 'GENERATED')
            ORDER BY ID DESC", conn, trans))
        {
            cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
            cmd.Parameters.AddWithValue("@Payee_OrgCode", billerOrgCode);
            object idValue = cmd.ExecuteScalar();
            if (idValue != null && idValue != DBNull.Value)
            {
                return Convert.ToInt64(idValue);
            }
        }

        return 0;
    }

    private static bool IsProformaInvoiceCandidateSelectionTableAvailable(SqlConnection conn, SqlTransaction trans)
    {
        using (SqlCommand cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.ProformaInvoice_CandidateSelection', 'U') IS NULL THEN 0 ELSE 1 END", conn))
        {
            if (trans != null)
            {
                cmd.Transaction = trans;
            }

            return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }
    }

    private static void EnsureProformaInvoiceCandidateSelectionTable(SqlConnection conn, SqlTransaction trans)
    {
        if (!IsProformaInvoiceCandidateSelectionTableAvailable(conn, trans))
        {
            throw new InvalidOperationException(GetMissingSelectionTableMessage());
        }
    }

    private static string GetMissingSelectionTableMessage()
    {
        return "Database migration missing: table dbo.ProformaInvoice_CandidateSelection is not present. Please execute the Phase-1 DB script on this environment.";
    }

    private void EnsureProformaInvoiceGenerated(int scheduleId, int billerOrgCode, int sponsoringOrgCode, SqlTransaction trans, SqlConnection conn)
    {
        int effectiveSponsoringOrg = sponsoringOrgCode > 0 ? sponsoringOrgCode : billerOrgCode;

        using (SqlCommand cmd = new SqlCommand("GenerateProformaInvoice", conn, trans))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@spOrgCode", effectiveSponsoringOrg);
            cmd.Parameters.AddWithValue("@Schedule_ID", scheduleId);
            cmd.Parameters.AddWithValue("@PayeeOrgCode", billerOrgCode);
            cmd.Parameters.AddWithValue("@DemandNoteid", DemandNoteId);
            cmd.Parameters.AddWithValue("@ServiceID", "BCAS01");
            cmd.Parameters.AddWithValue("@Created_By", Convert.ToString(HttpContext.Current.Session["UserId"]));
            cmd.ExecuteNonQuery();
        }
    }

    public void PaymentLastDate(int Schedule_ID, SqlTransaction trans, SqlConnection Conn)
    {
        using (SqlCommand cmd = new SqlCommand("PaymentLastDate", Conn, trans))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
            cmd.Parameters.Add("@LastDate", SqlDbType.Date).Direction = ParameterDirection.Output;
            cmd.ExecuteNonQuery();

            string id = Convert.ToString(cmd.Parameters["@LastDate"].Value);
            LastDate = Convert.ToDateTime(id);
        }
    }

    public void GenerateDemandNote(int Schedule_ID, int countRecord, string ServiceID, SqlTransaction trans, SqlConnection Conn)
    {
        using (SqlCommand cmd = new SqlCommand("InsertDemandNote", Conn, trans))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
            cmd.Parameters.AddWithValue("@countRecord", countRecord);
            cmd.Parameters.AddWithValue("@ServiceID", ServiceID);
            cmd.Parameters.AddWithValue("@Created_By", Convert.ToString(HttpContext.Current.Session["UserId"]));
            cmd.Parameters.Add("@DemandNoteid", SqlDbType.Int).Direction = ParameterDirection.Output;
            cmd.ExecuteNonQuery();

            string id = Convert.ToString(cmd.Parameters["@DemandNoteid"].Value);
            DemandNoteId = Convert.ToInt64(id);
        }
    }

    private void UpdateCanData(int Registration_Number, int Schedule_ID, long demandNoteId, SqlTransaction trans, SqlConnection Conn)
    {
        using (SqlCommand cmd = new SqlCommand("UpdateCandDemandNote", Conn, trans))
        {
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
            cmd.Parameters.AddWithValue("@Registration_Number", Registration_Number);
            cmd.Parameters.AddWithValue("@DemandNoteid", demandNoteId);
            cmd.ExecuteNonQuery();
        }
    }

    private void ShowAlertMessage(string msg)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("<script type='text/javascript'>");
        sb.Append("alert('");
        sb.Append(HttpUtility.JavaScriptStringEncode(msg));
        sb.Append("');");
        sb.Append("</script>");

        ClientScript.RegisterStartupScript(this.GetType(), "script", sb.ToString());
    }

    protected void ddlSchedule_SelectedIndexChanged(object sender, EventArgs e)
    {
        lblerror.Text = string.Empty;
        BindGrid();
    }

    protected void ddlBillerOrganisation_SelectedIndexChanged(object sender, EventArgs e)
    {
        lblerror.Text = string.Empty;
        gvAll.Visible = false;
        BindCourseSchedules();
    }

    protected void ddlOrganisation_SelectedIndexChanged(object sender, EventArgs e)
    {
        lblerror.Text = string.Empty;
        BindGrid();
    }
}

// using System;
// using System.Collections;
// using System.Configuration;
// using System.Data;
// using System.IO;
// using System.Web;
// using System.Web.Security;
// using System.Web.UI;
// using System.Web.UI.HtmlControls;
// using System.Web.UI.WebControls;
// using System.Web.UI.WebControls.WebParts;
// using System.Threading;
// using BCASClassLibrary;
// using System.Data.SqlClient;
// using System.Text;
// using System.Web.Services.Description;

// public partial class Forms_DetailsForms_BCAS_ProformaInvoice : System.Web.UI.Page
// {
//     TYP_BCAS_Approval objBCAS = new TYP_BCAS_Approval();
  
//     Int64 DemandNoteId = 0;
//     DateTime LastDate = DateTime.Today.AddDays(-2);
//     protected void Page_Load(object sender, EventArgs e)
//     {

//         if (!IsPostBack)
//         {
//             if ((Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0))
//             {
//                 HttpContext.Current.Response.Redirect("~/Home.aspx");
//             }
//             else
//             {

//                 using (DataTable dt = objBCAS.getBCASCourseSchedule())
//                 {
//                     if (dt.Rows.Count > 0)
//                     {
//                         ddlSchedule.DataSource = dt;
//                         ddlSchedule.DataTextField = "Course_Schedule"; // This is text displayed
//                         ddlSchedule.DataValueField = "Schedule_ID"; // This is the value returned
//                         ddlSchedule.DataBind();
//                     }

//                 }
//                 //Added for biller Organisation
//                 using (DataSet  dtOrg = TYP_PAYEE_ORGANISATION_MASTER.GetAllPayee_Organisation_Master())
//                 {
//                     if (dtOrg.Tables [0].Rows .Count > 0)
//                     {
//                         ddlBillerOrganisation.DataSource = dtOrg;
//                         ddlBillerOrganisation.DataValueField = "Payee_Organisation_Code";
//                         ddlBillerOrganisation.DataTextField = "Payee_Organisation_Name";
//                         ddlBillerOrganisation.DataBind();


//                         ddlBillerOrganisation.SelectedValue = Session["UserOrg"].ToString();
//                     }

//                 }

//                 using (DataTable dtOrg = objBCAS.getGetAllOrganisation ())
//                 {
//                     if (dtOrg.Rows.Count > 0)
//                     {
//                         ddlOrganisation.DataSource = dtOrg;
//                         ddlOrganisation.DataValueField = "Organisation_Code";
//                         ddlOrganisation.DataTextField = "Organisation_Name";
//                         ddlOrganisation.DataBind();


//                         ddlBillerOrganisation.SelectedValue = Session["UserOrg"].ToString();
//                     }

//                 }
               
//             }

//         }       

//     }    
    
//     private void ShowMessage(int count)
//     {

//         StringBuilder sb = new StringBuilder();

//         sb.Append("<script type = 'text/javascript'>");

//         sb.Append("alert('");

//         sb.Append(count.ToString());

//         sb.Append(" records demand note Generated !');");

//         sb.Append("</script>");

//         ClientScript.RegisterStartupScript(this.GetType(),

//                         "script", sb.ToString());

//     }    
    
//     private void BindGrid()
//     {
//         int scheduleID = Convert.ToInt32(ddlSchedule.SelectedValue);
//         int organisation = Convert.ToInt32(ddlBillerOrganisation.SelectedValue);
//         gvAll.Visible = true;

//         // Basic AVSEC candidates via DLL (joins Candidate_Registration only)
//         DataTable dt;
//         using (DataTable basic = objBCAS.getBCASApporvedCandidates(scheduleID, organisation))
//         {
//             dt = basic.Copy();
//         }

//         // Screeners candidates: Candidate_Registration_Screeners is not joined by the DLL SP,
//         // so query directly and merge the rows in.
//         string conStr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
//         using (SqlConnection con = new SqlConnection(conStr))
//         using (SqlCommand cmd = new SqlCommand(@"
//             SELECT
//                 nfc.Registration_No          AS Registration_Number,
//                 crs.Candidate_Name,
//                 crs.Sex_Code,
//                 ISNULL(dm.Description,  '')  AS Designation,
//                 ISNULL(qm.Description,  '')  AS Qualification,
//                 CONVERT(varchar(20), crs.DOB, 103) AS DOB,
//                 crs.Mobile_No,
//                 nfc.BCAS_Approval_Status,
//                 ISNULL(som.Organisation_Name, '') AS Organisation_Name,
//                 nfc.Schedule_ID,
//                 nfc.Demand_Note_ID
//             FROM NOMINATIONS_FOR_COURSES nfc
//             INNER JOIN Candidate_Registration_Screeners crs
//                    ON crs.Registration_Number = nfc.Registration_No
//             LEFT  JOIN Designation_Master dm
//                    ON dm.Designation_Code = crs.Designation_Code
//             LEFT  JOIN Qualification_Master qm
//                    ON qm.Qualification_Code = crs.Educational_Qualification_Code
//             LEFT  JOIN Sponsoring_Organisation_Master som
//                    ON som.Organisation_Code = crs.Organisation_Code
//             WHERE nfc.Schedule_ID = @Schedule_ID
//               AND (@Organisation_Code = 0 OR crs.BillerOrganisation_Code = @Organisation_Code)
//               AND nfc.BCAS_Approval_Status = 'Y'", con))
//         {
//             cmd.Parameters.AddWithValue("@Schedule_ID", scheduleID);
//             cmd.Parameters.AddWithValue("@Organisation_Code", organisation);
//             con.Open();
//             DataTable screeners = new DataTable();
//             new SqlDataAdapter(cmd).Fill(screeners);
//             if (screeners.Rows.Count > 0)
//                 dt.Merge(screeners);
//         }

//         gvAll.DataSource = dt;
//         gvAll.DataBind();
//     }
   
//     protected void OnPaging(object sender, GridViewPageEventArgs e)
//     {

//         gvAll.PageIndex = e.NewPageIndex;        
//         BindGrid(); 
//     }


//     protected void btnUpdateStatus_Click(object sender, EventArgs e)
//     {
//         if (ddlSchedule.SelectedValue == "0")
//         {
//             ShowAlertMessage("Please select Course Schedule !!");
//             lblerror.Text = "Please select Course Schedule !!";
//             return;
//         } 
//         if (ddlBillerOrganisation.SelectedValue == "0")
//         {
//             ShowAlertMessage("Please select Biller Organisation !!");
//             lblerror.Text = "Please select Biller Organisation !!";
//             return;
//         }
         
//         var a = gvAll.SelectedRow;
//         int count = 0;
//         int countRecord = 0;
//         string  allRegNO = "NA";
        
//         string ServiceID="BCAS01";
//         foreach (GridViewRow item in gvAll.Rows)
//         {
//             CheckBox chk = (CheckBox)item.Cells[0].FindControl("chk");
//             if (chk != null && chk.Checked)
//             {
//                 countRecord++;            
//                 if (allRegNO == "NA")
//                 {

//                     allRegNO = "'" + ((HyperLink)item.FindControl("Label1")).Text + "'";
//                 }
//                 else
//                 {
//                     allRegNO = allRegNO + ", " + "'" + ((HyperLink)item.FindControl("Label1")).Text + "'";
//                 }
//             }
//         }
        
//         int schId = Convert.ToInt32(ddlSchedule.SelectedValue);
       
//           string constr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
//             using (SqlConnection Conn = new SqlConnection(constr))
//             {
//                 Conn.Open();
//                 var trans=Conn.BeginTransaction();  
//                  try
//                 {

//                 PaymentLastDate(schId,  trans, Conn);

//                 if (LastDate >= DateTime.Today)
//                 {
//                     GenerateDemandNote(schId, countRecord, ServiceID, trans, Conn);

//                     foreach (GridViewRow item in gvAll.Rows)
//                     {
//                         CheckBox chk = (CheckBox)item.Cells[0].FindControl("chk");
//                         if (chk != null && chk.Checked)
//                         {
//                             count++;
//                             int reg = Convert.ToInt32(((HyperLink)item.FindControl("Label1")).Text);
//                             int schid = Convert.ToInt32(item.Cells[11].Text);

//                             UpdateCanData(reg, schid, DemandNoteId, trans, Conn);
//                         }
//                     }
//                     trans.Commit();
//                     ShowMessage(count);
//                     //DataBind();
//                     BindGrid();
//                     if (Conn.State != ConnectionState.Closed)
//                         Conn.Close();
//                     ShowMessage(countRecord);
        


//                 }
//                 else 
//                 {
//                     ShowAlertMessage("Last Date is Over !!");
//                     lblerror.Text = "Last Date is Over !!";
//                 }

//             }

//                 //GenerateDemandNote(schId, countRecord, ServiceID,trans,Conn);

//                 //foreach (GridViewRow item in gvAll.Rows)
//                 //{
//                 //    CheckBox chk = (CheckBox)item.Cells[0].FindControl("chk");
//                 //    if (chk != null && chk.Checked)
//                 //    {
//                 //        count++;
//                 //        UpdateCanData(Convert.ToInt32(((HyperLink)item.FindControl("Label1")).Text), Convert.ToInt32(item.Cells[10].Text), DemandNoteId,trans,Conn);
//                 //    }
//                 //}
//                 //trans.Commit();
//                 //ShowMessage(count);
//                 ////DataBind();
//                 //BindGrid();
//                 //if (Conn.State != ConnectionState.Closed )
//                 //           Conn.Close();
//                 //}
//                  catch (Exception ex)
//                  {
//                      trans.Rollback();
//                      trans.Dispose();
                     
//                  }
//             if (Conn.State != ConnectionState.Closed)
//                 Conn.Close();


//         }
       
//     }

//     public void PaymentLastDate(int Schedule_ID,  SqlTransaction trans, SqlConnection Conn)
//     {
//         try
//         {


//             using (SqlCommand cmd = new SqlCommand("PaymentLastDate", Conn))
//             {
//                 if (Conn.State != ConnectionState.Open)
//                     Conn.Open();
//                 cmd.Transaction = trans;
//                 cmd.CommandType = CommandType.StoredProcedure;
//                 cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
                
//                 cmd.Parameters.Add("@LastDate", SqlDbType.Date).Direction = ParameterDirection.Output;
//                 cmd.ExecuteNonQuery();

//                 string id = cmd.Parameters["@LastDate"].Value.ToString();

//                 LastDate = Convert.ToDateTime(id);

//             }
//         }

//         catch (Exception ex)
//         {
//             trans.Rollback();
//         }

//     }

//     public void GenerateDemandNote(int Schedule_ID, int countRecord, string ServiceID,SqlTransaction trans,SqlConnection Conn)
//     {
//         try
//         {
            
           
//                 using (SqlCommand cmd = new SqlCommand("InsertDemandNote", Conn))
//                 {
//                     if(Conn.State !=ConnectionState .Open )
//                             Conn.Open();
//                     cmd.Transaction = trans;
//                     cmd.CommandType = CommandType.StoredProcedure;
//                     cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
//                     cmd.Parameters.AddWithValue("@countRecord", countRecord);                  
//                     cmd.Parameters.AddWithValue("@ServiceID", ServiceID);
//                     string s = HttpContext.Current.Session["UserId"].ToString();
//                     cmd.Parameters.AddWithValue("@Created_By", HttpContext.Current.Session["UserId"].ToString());
//                     cmd.Parameters.Add("@DemandNoteid", SqlDbType.Int).Direction = ParameterDirection.Output; 
//                     cmd.ExecuteNonQuery();

//                     string id = cmd.Parameters["@DemandNoteid"].Value.ToString();

//                     DemandNoteId = Convert.ToInt64(id);
                   
//                 }
//             }
        
//         catch (Exception ex)
//         {
//             trans.Rollback();
//         }
//     }
//     private void UpdateCanData(int Registration_Number, int Schedule_ID, Int64 demandNoteId,SqlTransaction trans,SqlConnection Conn)
//     {
       
//             using (SqlCommand cmd = new SqlCommand("UpdateCandDemandNote", Conn))
//             {

//                 if (Conn.State != ConnectionState.Open)
//                     Conn.Open();
//                 cmd.Transaction = trans;
//                 cmd.CommandType = CommandType.StoredProcedure;
//                 cmd.Parameters.AddWithValue("@Schedule_ID", Schedule_ID);
//                 cmd.Parameters.AddWithValue("@Registration_Number", Registration_Number);
//                 cmd.Parameters.AddWithValue("@DemandNoteid", demandNoteId);
//                 cmd.ExecuteNonQuery();
               
//             }
       

//     }
//     private void ShowAlertMessage(string msg)
//     {

//         StringBuilder sb = new StringBuilder();

//         sb.Append("<script type = 'text/javascript'>");

//         sb.Append("alert('");

//         sb.Append(msg);

//         sb.Append("</script>");

//         ClientScript.RegisterStartupScript(this.GetType(),

//                         "script", sb.ToString());

//     }    

//     protected void ddlSchedule_SelectedIndexChanged(object sender, EventArgs e)
//     {
//         BindGrid();
//         lblerror.Text = "";
//     }

//     protected void ddlOrganisation_SelectedIndexChanged(object sender, EventArgs e)
//     {
//         lblerror.Text = "";
//         BindGrid();
//     }
// }
