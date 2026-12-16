using BCASClassLibrary;
using System;
using System.Collections;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;
using System.Xml.Linq;

public partial class Forms_DetailsForms_QrySuccessful_NEFT_RTGS_Transations : System.Web.UI.Page
{

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            if ((Convert.ToString(HttpContext.Current.Session["UserId"]).Trim().Length == 0))
            {
                HttpContext.Current.Response.Redirect("~/Home.aspx");
                return; // stop further execution after redirect
            }

            BindPayeeOrganisationDropdown();
        }
    }

    private void BindPayeeOrganisationDropdown()
    {
        if (Session["OrgName"] != null)
        {
            // A specific org is locked to this session -- bind list, then select it, then disable.
            using (DataSet dtOrg = TYP_PAYEE_ORGANISATION_MASTER.GetAllPayee_Organisation_Master())
            {
                if (dtOrg.Tables[0].Rows.Count > 0)
                {
                    ddlPayeeOrganisation.DataSource = dtOrg;
                    ddlPayeeOrganisation.DataValueField = "Payee_Organisation_Code";
                    ddlPayeeOrganisation.DataTextField = "Payee_Organisation_Name";
                    ddlPayeeOrganisation.DataBind();

                    string orgName = Session["OrgName"].ToString();
                    ListItem item = ddlPayeeOrganisation.Items.FindByText(orgName);
                    if (item != null)
                    {
                        ddlPayeeOrganisation.ClearSelection();
                        item.Selected = true;
                    }

                    ddlPayeeOrganisation.Enabled = false;
                }
            }
        }
        else
        {
            // No org restriction on this session -- just bind the full list, leave it selectable.
            using (DataSet dtOrg = TYP_PAYEE_ORGANISATION_MASTER.GetAllPayee_Organisation_Master())
            {
                if (dtOrg.Tables[0].Rows.Count > 0)
                {
                    ddlPayeeOrganisation.DataSource = dtOrg;
                    ddlPayeeOrganisation.DataValueField = "Payee_Organisation_Code";
                    ddlPayeeOrganisation.DataTextField = "Payee_Organisation_Name";
                    ddlPayeeOrganisation.DataBind();
                    ddlPayeeOrganisation.Enabled = true;
                }
            }
        }
    }

    protected void ddlPayeeOrganisation_SelectedIndexChanged(object sender, EventArgs e)
    {
        grdOrgWiseCount.DataBind();
        grdOrgWiseCount.Visible = true;
    }

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        grdOrgWiseCount.DataBind();
        grdOrgWiseCount.Visible = true;
    }
}