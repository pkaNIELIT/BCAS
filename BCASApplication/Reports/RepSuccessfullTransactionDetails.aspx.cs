using BCASClassLibrary;
using iTextSharp.text;
using iTextSharp.text.html.simpleparser;
using iTextSharp.text.pdf;
using System;
using System.Collections;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;
using System.Xml.Linq;

public partial class Reports_RepSuccessfullTransactionDetails : System.Web.UI.Page
{
    TYP_BCAS_Approval objBCAS = new TYP_BCAS_Approval();
    Table tbl = new Table();

    private T FindControlDeep<T>(Control root, string id) where T : Control
    {
        if (root == null)
        {
            return null;
        }

        Control direct = root.FindControl(id);
        if (direct is T)
        {
            return (T)direct;
        }

        foreach (Control child in root.Controls)
        {
            T found = FindControlDeep<T>(child, id);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private T RequireControl<T>(string id) where T : Control
    {
        T control = FindControlDeep<T>(this, id);
        if (control == null)
        {
            throw new InvalidOperationException("Control not found: " + id);
        }

        return control;
    }

    private TextBox StateFilterTextBox { get { return RequireControl<TextBox>("txtStateFilter"); } }
    private TextBox ScheduleFilterTextBox { get { return RequireControl<TextBox>("txtScheduleFilter"); } }
    private TextBox CourseFilterTextBox { get { return RequireControl<TextBox>("txtCourseFilter"); } }
    protected void Page_Load(object sender, EventArgs e)
    {
        cv1.ValueToCompare = DateTime.Now.ToShortDateString();
        cv2.ValueToCompare = DateTime.Now.ToShortDateString();


        if (!IsPostBack)
        {

            if ((Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0))
            {
                HttpContext.Current.Response.Redirect("~/Home.aspx");
            }
            else
            {

                if (Session["OrgName"] != null)
                {
                    lblHeading.Visible = true;
                    // [PHASE 1] Payment report is aligned to locked PI workflow.
                    lblHeading.Text = " Successful Payment Of :  " + Session["OrgName"].ToString() + " (LOCKED PI FLOW)";
                    string str = Session["UserId"].ToString();

                    string s = Session["OrgName"].ToString();
                    //ddlPayeeOrganisation.Items.FindByText(Session["OrgName"].ToString()).Selected = true;
                    ddlPayeeOrganisation.SelectedItem.Text = Session["OrgName"].ToString();
                    //lblOrg.Text = TYP_PAYEE_ORGANISATION_MASTER.GetPayee_OrganisationCode(Session["OrgName"].ToString()).ToString();
                    lblOrg.Text = TYP_PAYEE_ORGANISATION_MASTER.GetPayee_OrganisationCode(s.ToString()).ToString();
                    ddlPayeeOrganisation.Enabled = false;
                }
                else
                {
                    using (DataSet dtOrg = TYP_PAYEE_ORGANISATION_MASTER.GetAllPayee_Organisation_Master())
                    {
                        if (dtOrg.Tables[0].Rows.Count > 0)
                        {
                            ddlPayeeOrganisation.DataSource = dtOrg;
                            ddlPayeeOrganisation.DataValueField = "Payee_Organisation_Code";
                            ddlPayeeOrganisation.DataTextField = "Payee_Organisation_Name";
                            ddlPayeeOrganisation.DataBind();


                           // ddlBillerOrganisation.SelectedValue = Session["UserOrg"].ToString();
                        }

                    }
                    ddlPayeeOrganisation.Enabled = true;
                }


                //DisplayReports();
                //if (Convert.ToString(HttpContext.Current.Session["OrgName"]).Trim().Length == 0)
                //{
                //    lblHeading.Visible = false;
                //}
                //else 
                //{

                   
                //    //DropDownList item = ddlOrganisation.Items.FindByText(Session["OrgName"].ToString());
                //    //if (ddlOrganisation.Items.FindByText(Session["OrgName"].ToString().Trim()) != null)
                //    //{
                //    //    ddlOrganisation.Items.FindByText(Session["OrgName"].ToString()).Selected = true;
                //    //    ddlOrganisation.Enabled = false;
                //    //}
                //    //else
                //    //{
                //    //    using (DataTable dtOrg = objBCAS.getGetAllOrganisation())
                //    //    {
                //    //        if (dtOrg.Rows.Count > 0)
                //    //        {
                //    //            ddlOrganisation.DataSource = dtOrg;
                //    //            ddlOrganisation.DataBind();
                //    //        }

                //    //    }
                //    //}
                //}


            }

        }

    }
    
    protected void btnDisplay_Click(object sender, EventArgs e)
    {
        if (Page.IsValid)
        {
            //DateTime dt2 = Convert.ToDateTime(txtfrmDate.Text);
            //DateTime dt3 = Convert.ToDateTime(txttoDate.Text);
            //string dr12=String.Format("{0:dd-MMM-yyyy}", dt2);
            //string dr13=String.Format("{0:dd-MMM-yyyy}", dt3);
            //int result = string.Compare(dr12, dr13);
            DateTime date1 = DateTime.ParseExact(txtfrmDate.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            DateTime date2 = DateTime.ParseExact(txttoDate.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture);
            // Compare the DateTime objects
            int result = DateTime.Compare(date1, date2);
            if (result > 0)
            {
                imgExcel.Visible = false;
                imgpdf.Visible = false;
                divReportData.Visible = false;
                ShowTableHeader();
                ShowTableData();
                Page.ClientScript.RegisterStartupScript(this.GetType(), "TestFunction", "alert('From Date Must be Before To Date');", true);

            }
            else
            {
                imgExcel.Visible = true;
                imgpdf.Visible = true;
                divReportData.Visible = true;
                ShowTableHeader();
                ShowTableData();

            }
           
            lblHeading.Visible = true;
            lblHeading.Text = " Successful Payment Of :  " + ddlPayeeOrganisation.SelectedItem.Text + " (LOCKED PI FLOW)";
        }

    }

    private static string GetRowValue(DataRow row, params string[] columnCandidates)
    {
        foreach (string column in columnCandidates)
        {
            if (row.Table.Columns.Contains(column) && row[column] != DBNull.Value)
            {
                return Convert.ToString(row[column]);
            }
        }

        return string.Empty;
    }

    private DataTable ApplyPhase4Filters(DataTable source)
    {
        if (source == null)
        {
            return new DataTable();
        }

        DataTable filtered = source.Clone();
        string stateFilter = StateFilterTextBox.Text.Trim();
        string courseFilter = CourseFilterTextBox.Text.Trim();
        int scheduleId;
        bool hasScheduleFilter = Int32.TryParse(ScheduleFilterTextBox.Text.Trim(), out scheduleId) && scheduleId > 0;

        foreach (DataRow row in source.Rows)
        {
            if (hasScheduleFilter)
            {
                string rowSchedule = GetRowValue(row, "Schedule_ID", "ScheduleID", "Schedule Id");
                int rowScheduleId;
                if (!Int32.TryParse(rowSchedule, out rowScheduleId) || rowScheduleId != scheduleId)
                {
                    continue;
                }
            }

            if (stateFilter.Length > 0)
            {
                string candidateState = GetRowValue(row, "Candidate_Posted_State", "Posting State");
                string orgState = GetRowValue(row, "Organisation_State", "Organisation State");
                bool stateMatched = candidateState.IndexOf(stateFilter, StringComparison.OrdinalIgnoreCase) >= 0
                    || orgState.IndexOf(stateFilter, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!stateMatched)
                {
                    continue;
                }
            }

            if (courseFilter.Length > 0)
            {
                string course = GetRowValue(row, "Course_Name", "Course");
                if (course.IndexOf(courseFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
            }

            filtered.ImportRow(row);
        }

        return filtered;
    }

    protected void ShowTableHeaderPDF()
    {
        try
        {
            TableHeaderRow th5 = new TableHeaderRow();
            th5.CssClass = "head1";
            TableHeaderCell tcCol151 = new TableHeaderCell();
            tcCol151.Width = Unit.Percentage(19);
            tcCol151.Height = Unit.Pixel(24);
            // tcCol151.BackColor = System.Drawing.Color.Blue;
            tcCol151.HorizontalAlign = HorizontalAlign.Center;
            tcCol151.BorderWidth = 1;
            tcCol151.BorderColor = System.Drawing.Color.Chocolate;
            tcCol151.Text = "<b><b><b>Bureau of Civil Aviation Security</b></b> </b>";
            tcCol151.ColumnSpan = 10;
            th5.Cells.Add(tcCol151);

            tbl.Rows.Add(th5);

            TableHeaderRow th4 = new TableHeaderRow();
            th4.CssClass = "head1";
            TableHeaderCell tcCol141 = new TableHeaderCell();
            tcCol141.Width = Unit.Percentage(19);
            // tcCol141.Height = Unit.Pixel(14);
            tcCol141.HorizontalAlign = HorizontalAlign.Center;
            tcCol141.BorderWidth = 1;
            tcCol141.BorderColor = System.Drawing.Color.Chocolate;
            tcCol141.Text = "<b>Payment Report Generated on:</b> " + DateTime.Now.ToString("dd-MMM-yyyy");
            tcCol141.ColumnSpan = 10;
            th4.Cells.Add(tcCol141);

            tbl.Rows.Add(th4);


            TableHeaderRow th6 = new TableHeaderRow();
            th6.CssClass = "head1";
            TableHeaderCell tcCol161 = new TableHeaderCell();
            tcCol161.Width = Unit.Percentage(19);
            // tcCol141.Height = Unit.Pixel(14);
            tcCol161.HorizontalAlign = HorizontalAlign.Center;
            tcCol161.BorderWidth = 1;
            tcCol161.BorderColor = System.Drawing.Color.Chocolate;
            tcCol161.Text = "<b> Successful Payment of :</b> " + ddlPayeeOrganisation.SelectedItem.Text;
            tcCol161.ColumnSpan = 10;
            th6.Cells.Add(tcCol161);

            tbl.Rows.Add(th6);


            //TableHeaderRow th7 = new TableHeaderRow();
            //th7.CssClass = "head1";
            //TableHeaderCell tcCol171 = new TableHeaderCell();
            //tcCol171.Width = Unit.Percentage(19);
            //tcCol171.HorizontalAlign = HorizontalAlign.Center;
            //tcCol171.BorderWidth = 1;
            //tcCol171.BorderColor = System.Drawing.Color.Chocolate;
            //tcCol171.Text = "<b> Course Name :</b> " + ddlSchedule.SelectedItem.Text;
            //tcCol171.ColumnSpan = 10;
            //th7.Cells.Add(tcCol171);

            //tbl.Rows.Add(th7);


            TableHeaderRow th3 = new TableHeaderRow();
            th3.CssClass = "head1";
            TableHeaderCell tcCol131 = new TableHeaderCell();
            tcCol131.Width = Unit.Percentage(19);
            tcCol131.Height = Unit.Pixel(34);
            tcCol131.BorderWidth = 1;
            tcCol131.BorderColor = System.Drawing.Color.Chocolate;
            tcCol131.Text = "&nbsp;";
            tcCol131.ColumnSpan = 10;
            th3.Cells.Add(tcCol131);

            tbl.Rows.Add(th3);

            TableHeaderRow th2 = new TableHeaderRow();
            th2.CssClass = "head1";

            //TableHeaderCell tc2 = new TableHeaderCell();
            //tc2.Width = Unit.Percentage(100);

            TableHeaderCell tcCol11 = new TableHeaderCell();
            tcCol11.Width = Unit.Percentage(1);
            // tcCol11.RowSpan = 2;
            tcCol11.HorizontalAlign = HorizontalAlign.Center;
            tcCol11.Text = "S. No.";
            tcCol11.BorderWidth = 1;
            tcCol11.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol11);


            TableHeaderCell tcCol17 = new TableHeaderCell();
            //tcCol17.ColumnSpan = 2;
            tcCol17.Width = Unit.Percentage(15);
            tcCol17.HorizontalAlign = HorizontalAlign.Center;
            tcCol17.Text = "Organisation Name";
            tcCol17.BorderWidth = 1;
            tcCol17.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol17);

            TableHeaderCell tcCol12 = new TableHeaderCell();
            tcCol12.Width = Unit.Percentage(15);
            tcCol12.ColumnSpan = 2;
            tcCol12.HorizontalAlign = HorizontalAlign.Center;
            tcCol12.Text = "Proforma Invoice No";
            tcCol12.BorderWidth = 1;
            tcCol12.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol12);
           

            TableHeaderCell tcCol13 = new TableHeaderCell();
            //tcCol13.ColumnSpan = 2;
            tcCol13.Width = Unit.Percentage(15);
            tcCol13.HorizontalAlign = HorizontalAlign.Center;
            tcCol13.Text = "Candidates Count";
            tcCol13.BorderWidth = 1;
            tcCol13.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol13);

            TableHeaderCell tcCol14 = new TableHeaderCell();
            //tcCol14.ColumnSpan = 2;
            tcCol14.Width = Unit.Percentage(15);
            tcCol14.HorizontalAlign = HorizontalAlign.Center;
            tcCol14.Text = "Amount Recieved";
            tcCol14.BorderWidth = 1;
            tcCol14.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol14);

            TableHeaderCell tcCol15a = new TableHeaderCell();
            //tcCol15a.ColumnSpan = 2;
            tcCol15a.Width = Unit.Percentage(15);
            tcCol15a.HorizontalAlign = HorizontalAlign.Center;
            tcCol15a.Text = "Payment Date";
            tcCol15a.BorderWidth = 1;
            tcCol15a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol15a);

            TableHeaderCell tcCol15 = new TableHeaderCell();
            // tcCol15.ColumnSpan = 2;
            tcCol15.Width = Unit.Percentage(15);
            tcCol15.HorizontalAlign = HorizontalAlign.Center;
            tcCol15.Text = "Settled On";
            tcCol15.BorderWidth = 1;
            tcCol15.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol15);

            TableHeaderCell tcCol16 = new TableHeaderCell();
            tcCol16.ColumnSpan = 2;
            tcCol16.Width = Unit.Percentage(15);
            tcCol16.HorizontalAlign = HorizontalAlign.Center;
            tcCol16.Text = "Settled File Name";
            tcCol16.BorderWidth = 1;
            tcCol16.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol16);

            TableHeaderCell tcCol17a = new TableHeaderCell();
            tcCol17a.Width = Unit.Percentage(10);
            tcCol17a.HorizontalAlign = HorizontalAlign.Center;
            tcCol17a.Text = "Candidate Posted State";
            tcCol17a.BorderWidth = 1;
            tcCol17a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol17a);

            TableHeaderCell tcCol18a = new TableHeaderCell();
            tcCol18a.Width = Unit.Percentage(10);
            tcCol18a.HorizontalAlign = HorizontalAlign.Center;
            tcCol18a.Text = "Organisation State";
            tcCol18a.BorderWidth = 1;
            tcCol18a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol18a);

            TableHeaderCell tcCol19a = new TableHeaderCell();
            tcCol19a.Width = Unit.Percentage(8);
            tcCol19a.HorizontalAlign = HorizontalAlign.Center;
            tcCol19a.Text = "PI Status";
            tcCol19a.BorderWidth = 1;
            tcCol19a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol19a);

            TableHeaderCell tcCol20a = new TableHeaderCell();
            tcCol20a.Width = Unit.Percentage(8);
            tcCol20a.HorizontalAlign = HorizontalAlign.Center;
            tcCol20a.Text = "Reconciliation";
            tcCol20a.BorderWidth = 1;
            tcCol20a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol20a);

            TableHeaderCell tcCol21a = new TableHeaderCell();
            tcCol21a.Width = Unit.Percentage(8);
            tcCol21a.HorizontalAlign = HorizontalAlign.Center;
            tcCol21a.Text = "Exam Verification";
            tcCol21a.BorderWidth = 1;
            tcCol21a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol21a);

            TableHeaderCell tcCol22a = new TableHeaderCell();
            tcCol22a.Width = Unit.Percentage(8);
            tcCol22a.HorizontalAlign = HorizontalAlign.Center;
            tcCol22a.Text = "Invoice Status";
            tcCol22a.BorderWidth = 1;
            tcCol22a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol22a);

            //TableHeaderCell tcCol18a = new TableHeaderCell();
            //tcCol18a.ColumnSpan = 2;
            //tcCol18a.Width = Unit.Percentage(15);
            //tcCol18a.HorizontalAlign = HorizontalAlign.Center;
            //tcCol18a.Text = "Course_Schedule";
            //tcCol18a.BorderWidth = 1;
            //tcCol18a.BorderColor = System.Drawing.Color.White;
            //th2.Cells.Add(tcCol18a);


            tbl.Rows.Add(th2);
            divReportData.Controls.Add(tbl);


        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }

    }
    protected void ShowTableHeader()
    {
        try
        {


            TableHeaderRow th2 = new TableHeaderRow();
            th2.CssClass = "head1";

            //TableHeaderCell tc2 = new TableHeaderCell();
            //tc2.Width = Unit.Percentage(100);

            TableHeaderCell tcCol11 = new TableHeaderCell();
            tcCol11.Width = Unit.Percentage(1);
            // tcCol11.RowSpan = 2;
            tcCol11.HorizontalAlign = HorizontalAlign.Center;
            tcCol11.Text = "S. No.";
            tcCol11.BorderWidth = 1;
            tcCol11.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol11);

            TableHeaderCell tcCol17 = new TableHeaderCell();
            tcCol17.ColumnSpan = 1;
            tcCol17.Width = Unit.Percentage(15);
            tcCol17.HorizontalAlign = HorizontalAlign.Center;
            tcCol17.Text = "Organisation Name";
            tcCol17.BorderWidth = 1;
            tcCol17.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol17);


            TableHeaderCell tcCol12 = new TableHeaderCell();
            tcCol12.Width = Unit.Percentage(15);
            tcCol12.ColumnSpan = 2;
            tcCol12.HorizontalAlign = HorizontalAlign.Center;
            tcCol12.Text = "Proforma Invoice No";
            tcCol12.BorderWidth = 1;
            tcCol12.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol12);

            TableHeaderCell tcCol13 = new TableHeaderCell();
            //tcCol13.ColumnSpan = 2;
            tcCol13.Width = Unit.Percentage(15);
            tcCol13.HorizontalAlign = HorizontalAlign.Center;
            tcCol13.Text = "Candidates Count";
            tcCol13.BorderWidth = 1;
            tcCol13.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol13);

            TableHeaderCell tcCol14 = new TableHeaderCell();
            tcCol14.ColumnSpan = 1;
            tcCol14.Width = Unit.Percentage(15);
            tcCol14.HorizontalAlign = HorizontalAlign.Center;
            tcCol14.Text = "Amount Recieved";
            tcCol14.BorderWidth = 1;
            tcCol14.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol14);

            TableHeaderCell tcCol15a = new TableHeaderCell();
            tcCol15a.ColumnSpan = 1;
            tcCol15a.Width = Unit.Percentage(15);
            tcCol15a.HorizontalAlign = HorizontalAlign.Center;
            tcCol15a.Text = "Payment Date";
            tcCol15a.BorderWidth = 1;
            tcCol15a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol15a);

            TableHeaderCell tcCol15 = new TableHeaderCell();
            // tcCol15.ColumnSpan = 2;
            tcCol15.Width = Unit.Percentage(15);
            tcCol15.HorizontalAlign = HorizontalAlign.Center;
            tcCol15.Text = "Settled On";
            tcCol15.BorderWidth = 1;
            tcCol15.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol15);

            TableHeaderCell tcCol16 = new TableHeaderCell();
            tcCol16.ColumnSpan = 2;
            tcCol16.Width = Unit.Percentage(15);
            tcCol16.HorizontalAlign = HorizontalAlign.Center;
            tcCol16.Text = "Settled File Name";
            tcCol16.BorderWidth = 1;
            tcCol16.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol16);

            TableHeaderCell tcCol17a = new TableHeaderCell();
            tcCol17a.Width = Unit.Percentage(10);
            tcCol17a.HorizontalAlign = HorizontalAlign.Center;
            tcCol17a.Text = "Candidate Posted State";
            tcCol17a.BorderWidth = 1;
            tcCol17a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol17a);

            TableHeaderCell tcCol18a = new TableHeaderCell();
            tcCol18a.Width = Unit.Percentage(10);
            tcCol18a.HorizontalAlign = HorizontalAlign.Center;
            tcCol18a.Text = "Organisation State";
            tcCol18a.BorderWidth = 1;
            tcCol18a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol18a);

            TableHeaderCell tcCol19a = new TableHeaderCell();
            tcCol19a.Width = Unit.Percentage(8);
            tcCol19a.HorizontalAlign = HorizontalAlign.Center;
            tcCol19a.Text = "PI Status";
            tcCol19a.BorderWidth = 1;
            tcCol19a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol19a);

            TableHeaderCell tcCol20a = new TableHeaderCell();
            tcCol20a.Width = Unit.Percentage(8);
            tcCol20a.HorizontalAlign = HorizontalAlign.Center;
            tcCol20a.Text = "Reconciliation";
            tcCol20a.BorderWidth = 1;
            tcCol20a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol20a);

            TableHeaderCell tcCol21a = new TableHeaderCell();
            tcCol21a.Width = Unit.Percentage(8);
            tcCol21a.HorizontalAlign = HorizontalAlign.Center;
            tcCol21a.Text = "Exam Verification";
            tcCol21a.BorderWidth = 1;
            tcCol21a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol21a);

            TableHeaderCell tcCol22a = new TableHeaderCell();
            tcCol22a.Width = Unit.Percentage(8);
            tcCol22a.HorizontalAlign = HorizontalAlign.Center;
            tcCol22a.Text = "Invoice Status";
            tcCol22a.BorderWidth = 1;
            tcCol22a.BorderColor = System.Drawing.Color.White;
            th2.Cells.Add(tcCol22a);

            //TableHeaderCell tcCol18a = new TableHeaderCell();
            //tcCol18a.ColumnSpan = 2;
            //tcCol18a.Width = Unit.Percentage(15);
            //tcCol18a.HorizontalAlign = HorizontalAlign.Center;
            //tcCol18a.Text = "Course_Schedule";
            //tcCol18a.BorderWidth = 1;
            //tcCol18a.BorderColor = System.Drawing.Color.White;
            //th2.Cells.Add(tcCol18a);

            tbl.Rows.Add(th2);
            divReportData.Controls.Add(tbl);
        }
        catch (Exception ex)
        {
            // ShowAlert(ex.Message);
        }

    }
    protected void ShowTableData()
    {
        try
        {
            // ShowTableHeader();

            int i = 0, j = 0;
            Int64 totUnderTrained = 0, totCertified = 0;
            string constr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
            SqlConnection con = new SqlConnection(constr);

            SqlCommand scCommand = new SqlCommand("repSuccessfullTransactionDetails", new SqlConnection(con.ConnectionString));
            scCommand.CommandType = CommandType.StoredProcedure;



            if (Session["OrgName"] != null)
            {
                scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(lblOrg.Text.ToString());
            }

            else
            {
                scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);
            }

            //scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);
            //scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);

            scCommand.Parameters.Add("@frmDate", SqlDbType.Date).Value = Convert.ToDateTime(txtfrmDate.Text.ToString());
            scCommand.Parameters.Add("@toDate", SqlDbType.Date).Value = Convert.ToDateTime(txttoDate.Text.ToString());
            //scCommand.Parameters.Add("@Schedule", SqlDbType.BigInt).Value = Convert.ToInt32(ddlSchedule.SelectedValue);

            scCommand.CommandTimeout = 50000;

            if (scCommand.Connection.State == ConnectionState.Closed)
            {
                scCommand.Connection.Open();
            }

            SqlDataAdapter da = new SqlDataAdapter(scCommand);
            DataSet ds = new DataSet();

            da.Fill(ds);
            DataTable reportRows = ApplyPhase4Filters(ds.Tables[0]);

            for (j = 0; j < reportRows.Rows.Count; j++)
            {
                DataRow reportRow = reportRows.Rows[j];
                TableRow tr = new TableRow();
                if (i % 2 == 0)
                    tr.CssClass = "gdalternate1";
                else
                    tr.CssClass = "gdrow1";
                i++;
                TableCell tdRow = new TableCell();
                tdRow.Width = Unit.Percentage(1);
                tdRow.Text = (j + 1).ToString();
                tdRow.HorizontalAlign = HorizontalAlign.Center;
                tdRow.BorderWidth = 1;
                tdRow.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow);


                TableCell tdRow4 = new TableCell();
                tdRow4.Width = Unit.Percentage(8);
                tdRow4.ColumnSpan = 1;
                tdRow4.Text = GetRowValue(reportRow, "Payee_Organisation_Name", "Organisation_Name");
                tdRow4.HorizontalAlign = HorizontalAlign.Right;
                tdRow4.BorderWidth = 1;
                tdRow4.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow4);

                TableCell tdRow1 = new TableCell();
                tdRow1.Width = Unit.Percentage(17);
                tdRow1.ColumnSpan = 2;
                tdRow1.Text = GetRowValue(reportRow, "ProformaInvoiceNo");
                tdRow1.HorizontalAlign = HorizontalAlign.Center;
                tdRow1.BorderWidth = 1;
                tdRow1.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow1);

                TableCell tdRow2 = new TableCell();
                tdRow2.Width = Unit.Percentage(8);
                tdRow2.Text = GetRowValue(reportRow, "NoOfCandidates", "LockedCandidateCount");
                tdRow2.HorizontalAlign = HorizontalAlign.Center;
                tdRow2.BorderWidth = 1;
                tdRow2.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow2);

                TableCell tdRow3 = new TableCell();
                tdRow3.Width = Unit.Percentage(8);
                tdRow3.ColumnSpan = 1;
                tdRow3.Text = GetRowValue(reportRow, "Amount_Recieved", "Reconciled_Amount");
                tdRow3.HorizontalAlign = HorizontalAlign.Center;
                tdRow3.BorderWidth = 1;
                tdRow3.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow3);


                TableCell tdRow15 = new TableCell();
                tdRow15.Width = Unit.Percentage(8);
                tdRow15.ColumnSpan = 1;
                tdRow15.Text = GetRowValue(reportRow, "Date_of_Payment", "SettledDate");
                tdRow15.HorizontalAlign = HorizontalAlign.Center;
                tdRow15.BorderWidth = 1;
                tdRow15.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow15);

                TableCell tdRow14 = new TableCell();
                tdRow14.Width = Unit.Percentage(8);
                tdRow14.Text = GetRowValue(reportRow, "Settled_On");
                tdRow14.HorizontalAlign = HorizontalAlign.Center;
                tdRow14.BorderWidth = 1;
                tdRow14.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow14);


                TableCell tdRow21 = new TableCell();
                tdRow21.Width = Unit.Percentage(8);
                tdRow21.ColumnSpan = 2;
                tdRow21.Text = GetRowValue(reportRow, "Settled_FileName");
                tdRow21.HorizontalAlign = HorizontalAlign.Center;
                tdRow21.BorderWidth = 1;
                tdRow21.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow21);

                TableCell tdRow22 = new TableCell();
                tdRow22.Text = GetRowValue(reportRow, "Candidate_Posted_State", "Posting State");
                tdRow22.HorizontalAlign = HorizontalAlign.Center;
                tdRow22.BorderWidth = 1;
                tdRow22.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow22);

                TableCell tdRow23 = new TableCell();
                tdRow23.Text = GetRowValue(reportRow, "Organisation_State", "Organisation State");
                tdRow23.HorizontalAlign = HorizontalAlign.Center;
                tdRow23.BorderWidth = 1;
                tdRow23.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow23);

                TableCell tdRow24 = new TableCell();
                tdRow24.Text = GetRowValue(reportRow, "PIStatus", "PI_Status");
                tdRow24.HorizontalAlign = HorizontalAlign.Center;
                tdRow24.BorderWidth = 1;
                tdRow24.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow24);

                TableCell tdRow25 = new TableCell();
                tdRow25.Text = GetRowValue(reportRow, "ReconciliationStatus");
                tdRow25.HorizontalAlign = HorizontalAlign.Center;
                tdRow25.BorderWidth = 1;
                tdRow25.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow25);

                TableCell tdRow26 = new TableCell();
                tdRow26.Text = GetRowValue(reportRow, "ExamStatus", "Exam_Verification_Status");
                tdRow26.HorizontalAlign = HorizontalAlign.Center;
                tdRow26.BorderWidth = 1;
                tdRow26.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow26);

                TableCell tdRow27 = new TableCell();
                tdRow27.Text = GetRowValue(reportRow, "Upload_Status", "Tax_Invoice_Status");
                tdRow27.HorizontalAlign = HorizontalAlign.Center;
                tdRow27.BorderWidth = 1;
                tdRow27.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow27);

                tbl.Rows.Add(tr);
                divReportData.Controls.Add(tbl);
                // LblRptSubHeader.Text = strHead;
            }

            scCommand.Connection.Close();
        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }
    }
    protected void ShowTableDataPDF()
    {
        try
        {
            ShowTableHeaderPDF();

            //TableRow tdRow35 = new TableRow();
            //tbl.Rows.Add(tdRow35);
            //divReportData.Controls.Add(tbl);
            ShowTableDataPDFDisplay();

        }
        catch (Exception ex)
        {
            // ShowAlert(ex.Message);
        }
    }
    protected void ShowTableDataPDFDisplay()
    {
        try
        {
            // ShowTableHeader();

            int i = 0, j = 0;
            Int64 totUnderTrained = 0, totCertified = 0;
            string constr = ConfigurationManager.ConnectionStrings["BCASConnectionString"].ConnectionString;
            SqlConnection con = new SqlConnection(constr);

            SqlCommand scCommand = new SqlCommand("repSuccessfullTransactionDetails", new SqlConnection(con.ConnectionString));
            scCommand.CommandType = CommandType.StoredProcedure;



            if (Session["OrgName"] != null)
            {
                scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(lblOrg.Text.ToString());
            }

            else
            {
                scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);
            }

            //scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);
            scCommand.Parameters.Add("@frmDate", SqlDbType.Date).Value = Convert.ToDateTime(txtfrmDate.Text.ToString());
            scCommand.Parameters.Add("@toDate", SqlDbType.Date).Value = Convert.ToDateTime(txttoDate.Text.ToString());
            //scCommand.Parameters.Add("@Org", SqlDbType.BigInt).Value = Convert.ToInt32(ddlPayeeOrganisation.SelectedValue);

            //scCommand.Parameters.Add("@Schedule", SqlDbType.BigInt).Value = Convert.ToInt32(ddlSchedule.SelectedValue);

            scCommand.CommandTimeout = 50000;

            if (scCommand.Connection.State == ConnectionState.Closed)
            {
                scCommand.Connection.Open();
            }

            SqlDataAdapter da = new SqlDataAdapter(scCommand);
            DataSet ds = new DataSet();

            da.Fill(ds);
            DataTable reportRows = ApplyPhase4Filters(ds.Tables[0]);

            for (j = 0; j < reportRows.Rows.Count; j++)
            {
                DataRow reportRow = reportRows.Rows[j];
                TableRow tr = new TableRow();
                if (i % 2 == 0)
                    tr.CssClass = "gdalternate1";
                else
                    tr.CssClass = "gdrow1";
                i++;
                TableCell tdRow = new TableCell();
                tdRow.Width = Unit.Percentage(1);
                tdRow.Text = (j + 1).ToString();
                tdRow.HorizontalAlign = HorizontalAlign.Center;
                tdRow.BorderWidth = 1;
                tdRow.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow);

                TableCell tdRow4 = new TableCell();
                tdRow4.Width = Unit.Percentage(8);
                tdRow4.ColumnSpan = 1;
                tdRow4.Text = GetRowValue(reportRow, "Payee_Organisation_Name", "Organisation_Name");
                tdRow4.HorizontalAlign = HorizontalAlign.Right;
                tdRow4.BorderWidth = 1;
                tdRow4.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow4);

                TableCell tdRow1 = new TableCell();
                tdRow1.Width = Unit.Percentage(17);
                tdRow1.ColumnSpan = 2;
                tdRow1.Text = GetRowValue(reportRow, "ProformaInvoiceNo");
                tdRow1.HorizontalAlign = HorizontalAlign.Center;
                tdRow1.BorderWidth = 1;
                tdRow1.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow1);

                TableCell tdRow2 = new TableCell();
                tdRow2.Width = Unit.Percentage(8);
                tdRow2.Text = GetRowValue(reportRow, "NoOfCandidates", "LockedCandidateCount");
                tdRow2.HorizontalAlign = HorizontalAlign.Center;
                tdRow2.BorderWidth = 1;
                tdRow2.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow2);

                TableCell tdRow3 = new TableCell();
                tdRow3.Width = Unit.Percentage(8);
                tdRow3.Text = GetRowValue(reportRow, "Amount_Recieved", "Reconciled_Amount");
                tdRow3.HorizontalAlign = HorizontalAlign.Center;
                tdRow3.BorderWidth = 1;
                tdRow3.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow3);

                TableCell tdRow15 = new TableCell();
                tdRow15.Width = Unit.Percentage(8);
                tdRow15.ColumnSpan = 1;
                tdRow15.Text = GetRowValue(reportRow, "Date_of_Payment", "SettledDate");
                tdRow15.HorizontalAlign = HorizontalAlign.Center;
                tdRow15.BorderWidth = 1;
                tdRow15.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow15);

                TableCell tdRow14 = new TableCell();
                tdRow14.Width = Unit.Percentage(8);
                tdRow14.Text = GetRowValue(reportRow, "Settled_On");
                tdRow14.HorizontalAlign = HorizontalAlign.Center;
                tdRow14.BorderWidth = 1;
                tdRow14.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow14);

                TableCell tdRow16 = new TableCell();
                tdRow16.Width = Unit.Percentage(8);
                tdRow16.ColumnSpan = 2;
                tdRow16.Text = GetRowValue(reportRow, "Settled_FileName");
                tdRow16.HorizontalAlign = HorizontalAlign.Center;
                tdRow16.BorderWidth = 1;
                tdRow16.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow16);

                TableCell tdRow22 = new TableCell();
                tdRow22.Text = GetRowValue(reportRow, "Candidate_Posted_State", "Posting State");
                tdRow22.HorizontalAlign = HorizontalAlign.Center;
                tdRow22.BorderWidth = 1;
                tdRow22.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow22);

                TableCell tdRow23 = new TableCell();
                tdRow23.Text = GetRowValue(reportRow, "Organisation_State", "Organisation State");
                tdRow23.HorizontalAlign = HorizontalAlign.Center;
                tdRow23.BorderWidth = 1;
                tdRow23.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow23);

                TableCell tdRow24 = new TableCell();
                tdRow24.Text = GetRowValue(reportRow, "PIStatus", "PI_Status");
                tdRow24.HorizontalAlign = HorizontalAlign.Center;
                tdRow24.BorderWidth = 1;
                tdRow24.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow24);

                TableCell tdRow25 = new TableCell();
                tdRow25.Text = GetRowValue(reportRow, "ReconciliationStatus");
                tdRow25.HorizontalAlign = HorizontalAlign.Center;
                tdRow25.BorderWidth = 1;
                tdRow25.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow25);

                TableCell tdRow26 = new TableCell();
                tdRow26.Text = GetRowValue(reportRow, "ExamStatus", "Exam_Verification_Status");
                tdRow26.HorizontalAlign = HorizontalAlign.Center;
                tdRow26.BorderWidth = 1;
                tdRow26.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow26);

                TableCell tdRow27 = new TableCell();
                tdRow27.Text = GetRowValue(reportRow, "Upload_Status", "Tax_Invoice_Status");
                tdRow27.HorizontalAlign = HorizontalAlign.Center;
                tdRow27.BorderWidth = 1;
                tdRow27.BorderColor = System.Drawing.Color.White;
                tr.Cells.Add(tdRow27);

                tbl.Rows.Add(tr);
                divReportData.Controls.Add(tbl);

                // LblRptSubHeader.Text = strHead;
            }

            scCommand.Connection.Close();
        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }
    }
    protected void imgPDF_Click(object sender, ImageClickEventArgs e)
    {
        try
        {
            StringWriter sw = new StringWriter();
            HtmlTextWriter hw = new HtmlTextWriter(sw);
            hw.AddAttribute("border", "1");
            hw.RenderBeginTag(HtmlTextWriterTag.Font);
            hw.AddStyleAttribute(HtmlTextWriterStyle.FontSize, "10");

            divReportData.Visible = true;
            tbl.BorderStyle = BorderStyle.Solid;
            //tbl.CssClass = "sample3";
            tbl.CssClass = "head1";

            tbl.Width = Unit.Percentage(400);

            ShowTableDataPDF();
            divReportData.Controls.Add(tbl);
            
            divReportData.RenderControl(hw);
            hw.RenderEndTag();
            Response.Clear();
            StringReader sr = new StringReader(sw.ToString());
            //Document pdfDoc = new Document(PageSize.A4.Rotate(), 5f, 5f, 5f, 0f);
            Document pdfDoc = new Document(PageSize.A4.Rotate());

            HTMLWorker htmlparser = new HTMLWorker(pdfDoc);
            PdfWriter.GetInstance(pdfDoc, Response.OutputStream);
            pdfDoc.Open();
            htmlparser.Parse(sr);
            pdfDoc.Close();
            Response.ContentType = "application/pdf";
            Response.AddHeader("content-disposition", "attachment;filename=SuccessfulTransactionDetails.pdf");
            Response.Cache.SetCacheability(HttpCacheability.NoCache);

            Response.Write(pdfDoc);
            Response.End();

        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }
    }
    protected void imgExcel_Click(object sender, ImageClickEventArgs e)
    {
        try
        {
            System.IO.StringWriter StringWrite = new System.IO.StringWriter();
            Html32TextWriter htmlWrite;
            divReportData.Visible = true;
            ShowTableDataPDF();
            //divReportData.Controls.Add(tbl);
            SanitizeControls(divReportData);
            Response.Clear();
            Response.AddHeader("content-disposition", "attachment;filename=SuccessfullTransactionDetails.xls");
            Response.Charset = "";
            Response.ContentType = "application/vnd.xls";
            htmlWrite = new Html32TextWriter(StringWrite);
            divReportData.RenderControl(htmlWrite);
            Response.Write(StringWrite.ToString());
            Response.End();



            //StringWriter sw = new StringWriter();
            //HtmlTextWriter hw = new HtmlTextWriter(sw);
            //hw.AddAttribute("border", "1");
            //hw.RenderBeginTag(HtmlTextWriterTag.Font);
            //hw.AddStyleAttribute(HtmlTextWriterStyle.FontSize, "10");

            //divReportData.Visible = true;
            //tbl.BorderStyle = BorderStyle.Solid;
            ////tbl.CssClass = "sample3";
            //tbl.CssClass = "head1";

            //tbl.Width = Unit.Percentage(400);

            //ShowTableDataPDF();
            //divReportData.Controls.Add(tbl);

            //divReportData.RenderControl(hw);
            //hw.RenderEndTag();
            //Response.Clear();
            //StringReader sr = new StringReader(sw.ToString());
            //Document pdfDoc = new Document(PageSize.A4.Rotate(), 5f, 5f, 5f, 0f);

            //HTMLWorker htmlparser = new HTMLWorker(pdfDoc);
            //PdfWriter.GetInstance(pdfDoc, Response.OutputStream);
            //pdfDoc.Open();
            //htmlparser.Parse(sr);
            //pdfDoc.Close();
            //Response.ContentType = "application/vnd-xls";
            //Response.AddHeader("content-disposition", "attachment;filename=CandidateDetails.xls");
            //Response.Cache.SetCacheability(HttpCacheability.NoCache);

            //Response.Write(pdfDoc);
            //Response.End();

        }
        catch (Exception ex)
        {
            //ShowAlert(ex.Message);
        }
    }


    protected void txtfrmDate_TextChanged(object sender, EventArgs e)
    {

        DateTime dt1 = DateTime.Now;
        //string dr11 = String.Format("{0:dd-MMM-yyyy}", dt1);
        //DateTime dt2 = Convert.ToDateTime(txtfrmDate.Text);
        //string dr12 = String.Format("{0:dd-MMM-yyyy}", dt2);
        //int r1 = string.Compare(dr12, dr11);

        DateTime date2 = DateTime.ParseExact(txtfrmDate.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture);
        int r1 = DateTime.Compare(dt1, date2);
        if (r1 < 0)
        {
            Page.ClientScript.RegisterStartupScript(this.GetType(), "TestFunction", "alert('From Date Must Not Be later than the Current Date');", true);
        }
    }

    protected void txttoDate_TextChanged(object sender, EventArgs e)
    {
        DateTime dt1 = DateTime.Now;
        //string dr11 = String.Format("{0:dd-MMM-yyyy}", dt1);
        //DateTime dt3 = Convert.ToDateTime(txttoDate.Text);
        //string dr13 = String.Format("{0:dd-MMM-yyyy}", dt3);
        //int r2 = string.Compare(dr13, dr11);

        DateTime date1 = DateTime.ParseExact(txttoDate.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture);
        // Compare the DateTime objects
        int r2 = DateTime.Compare(dt1, date1);
        if (r2 < 0)
        {
            Page.ClientScript.RegisterStartupScript(this.GetType(), "TestFunction", "alert('To Date Must Not Be later than the Current Date');", true);
        }
    }

    private void SanitizeControls(Control parentControl)
    {
        foreach (Control c in parentControl.Controls)
        {
            // Recursively call for child controls
            SanitizeControls(c);

            // HTML-encode text content of common display controls
            // C# 5 compatible syntax (using 'as' operator and a null check)
            LiteralControl literal = c as LiteralControl;
            if (literal != null)
            {
                literal.Text = HttpUtility.HtmlEncode(literal.Text);
            }
            else
            {
                Label label = c as Label;
                if (label != null)
                {
                    label.Text = HttpUtility.HtmlEncode(label.Text);
                }
                else
                {
                    HyperLink hyperLink = c as HyperLink;
                    if (hyperLink != null)
                    {
                        hyperLink.Text = HttpUtility.HtmlEncode(hyperLink.Text);
                    }
                }
            }
        }
    }
}
