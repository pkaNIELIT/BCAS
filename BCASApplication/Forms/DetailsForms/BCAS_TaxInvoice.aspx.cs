using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Forms_DetailsForms_BCAS_TaxInvoice : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0)
        {
            HttpContext.Current.Response.Redirect("~/Home.aspx");
        }
    }

    protected void ddlSchedule_SelectedIndexChanged(object sender, EventArgs e)
    {
    }

    protected void ddlOrganisation_SelectedIndexChanged(object sender, EventArgs e)
    {
    }

    protected void ddlBillerOrganisation_SelectedIndexChanged(object sender, EventArgs e)
    {
    }

    protected void OnPaging(object sender, GridViewPageEventArgs e)
    {
    }

    protected void btnUpdateStatus_Click(object sender, EventArgs e)
    {
    }
}
