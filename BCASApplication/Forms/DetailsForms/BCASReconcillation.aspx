
<%@ Page Language="C#" MasterPageFile="~/MasterPage.master" AutoEventWireup="true" CodeFile="BCASReconcillation.aspx.cs" Inherits="Forms_DetailsForms_BCASReconcillation" Culture="en-GB" Title="BCAS Reconcillation" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" Runat="Server">
    
    <script type="text/javascript">
function checkAllRecon()
{
    var objRef = (window.event && (window.event.srcElement || window.event.target)) || null;
    if (!objRef)
        return;

    var objRefAny = objRef;
    // @ts-ignore legacy DOM object from inline onclick
    var isChecked = objRefAny.checked ? true : false;

    // @ts-ignore legacy DOM object from inline onclick
    var GridView = objRefAny.parentNode.parentNode.parentNode;
    var inputList = GridView.getElementsByTagName("input");
    for (var i = 0; i < inputList.length; i++)
    {
        var row = inputList[i].parentNode.parentNode;
        if (inputList[i].type == "checkbox" && objRef != inputList[i])
        {
            if (isChecked)
            {
                inputList[i].checked = true;
            }
            else
            {
                if (row.rowIndex % 2 == 0)
                {
                    row.style.backgroundColor = "#C2D69B";
                }
                else
                {
                    row.style.backgroundColor = "white";
                }
                inputList[i].checked = false;
            }
        }
    }
}

function ValidateFormFields() {
    var upload = document.getElementById("<%=flUpload.ClientID %>");
    var uploadAny = upload;
    // @ts-ignore legacy file input access
    if (uploadAny == null || uploadAny.value == "")
    {
        alert("Browse File Upload");
        return false;
    }
    return true;
}
</script>
    
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" Runat="Server">
    <table width="100%" align="center" >
    <tr>
        <td colspan="2" align="center"  >
            &nbsp;</td>
    </tr>
         <tr>
        <td width="30%" >
            </td>
        <td width="70%" >
            </td>
    </tr>
         <tr>
        <td width="30%" >
            </td>
        <td width="70%" >
            </td>
    </tr>
    <tr>
        <td colspan="2" align="center"  >
            <asp:Label ID="lblHeading" runat="server" Font-Bold="True" ForeColor="#990000" 
                Text="BCAS Online Payment Reconcillation"></asp:Label>
        </td>
    </tr>
    <tr>
        <td width="30%" >
            </td>
        <td width="70%" >
            <asp:UpdatePanel ID="UpdatePanel3" runat="server">
                                            <ContentTemplate>
            <asp:Label ID="lblerror" runat="server" Text=""
                        ForeColor="Red"></asp:Label>
                                                  </ContentTemplate>                                         
                                        </asp:UpdatePanel>
            </td>
    </tr>
    <tr align="center" >
        <td width="30%" colspan="2" style="width: 100%"  >            
            <table width="65%" align="center" border="2"  >
                <tr>
        <td width="30%" >
            <asp:Label ID="Label11" runat="server" SkinID="CaptionLabel" Text="Upload MS-Excel File (.xls/xlsx) &lt;b class='mandatory'&gt;*&lt;/b&gt;"></asp:Label>
            </td>
        <td width="70%" >
             <asp:FileUpload ID="flUpload" runat="server" Width="485px" />
                <asp:HiddenField ID="flpath" runat="server" />
                <%-- [PHASE 2 | ITEM B] Accepted template details for reconciliation uploads. --%>
                <br />
                <asp:Label ID="lblAcceptedFormat" runat="server" ForeColor="#333333" Text="Accepted sheet: PaymentRecords. Required columns include BD Ref No, Transaction ID and Amount. Max size: 10 MB."></asp:Label>
                <br />
                <asp:Button ID="btnDownloadSample" runat="server" Text="Download Sample Excel" OnClick="btnDownloadSample_Click" />
            </td>
    </tr>

            </table>
            
            </td>
    </tr>
    <tr>
        <td width="30%"  style="width: 10%" align="center"  >
            </td>
        <td width="30%"  style="width: 100%" align="center"  >            
            &nbsp;
 <div id="divValidateData" runat="server" visible="false" height="150px" width="300px"
        >
        <table class="sample3" id="tblValidateData" style="width: 100%; text-align: left"
            border="0" cellpadding="3" cellspacing="1">
            <tr class="head1">
                <td align="left" colspan="2">
                    Validate Data
                </td>
            </tr>
            <tr class="gdrow1">
                <td width="20%">
                    Total Records
                </td>
                <td width="80%">
                    <asp:Label ID="lblTotalRecords" runat="server"></asp:Label>
                </td>
            </tr>
            <tr class="gdalternate1">
                <td width="40%">
                    Successful Records
                </td>
                <td>
                    <asp:Label ID="lblValidateRecords" runat="server"></asp:Label>
                </td>
            </tr>
             <tr class="gdrow1">
                <td width="40%" valign="top">
                    Refund Records
                </td>
                <td>
                     <asp:label id="lblRefundRecords" runat="server"></asp:label>
                </td>
            </tr>
                     <tr class="gdrow1">
                        <td width="40%" valign="top">
                            Failed Records
                        </td>
                        <td>
                            <asp:Label ID="lblFailedRecords" runat="server"></asp:Label>
                        </td>
                    </tr>
                     <tr class="gdalternate1">
                        <td width="40%" valign="top">
                            Duplicate Records
                        </td>
                        <td>
                            <asp:Label ID="lblDuplicateRecords" runat="server" Text="0"></asp:Label>
                        </td>
                    </tr>
                     <tr class="gdrow1">
                        <td width="40%" valign="top">
                            Amount Mismatch Records
                        </td>
                        <td>
                            <asp:Label ID="lblAmountMismatchRecords" runat="server" Text="0"></asp:Label>
                        </td>
                    </tr>
                     <tr class="gdalternate1">
                        <td width="40%" valign="top">
                            Unknown Transaction Records
                        </td>
                        <td>
                            <asp:Label ID="lblUnknownTxnRecords" runat="server" Text="0"></asp:Label>
                        </td>
                    </tr>
                     <tr class="gdrow1">
                        <td width="40%" valign="top">
                            Already Reconciled Records
                        </td>
                        <td>
                            <asp:Label ID="lblAlreadyReconciledRecords" runat="server" Text="0"></asp:Label>
                        </td>
                    </tr>
                    <tr class="gdrow1">
                        <td width="40%" colspan="2">
                            <asp:Label ID="Label12" runat="server" Text="The unsaved records may be due to data discrepancies, duplicate rows, amount mismatch or unknown transaction IDs."
                                ForeColor="Red"></asp:Label>
                        </td>
                    </tr>
                </table>
            </div>

        </td>
    </tr>
    <tr>
        <td width="30%" colspan="2" style="width: 100%" align="center"  >            
            &nbsp;</td>
    </tr>
    <tr align="center">
        <td width="30%" colspan="2" align="center"   >            
           <div align="center">
    <asp:GridView ID="gvAll" runat="server"  

    AutoGenerateColumns = "False" Font-Names = "Arial" 

    Font-Size = "11pt" AlternatingRowStyle-BackColor = "#C2D69B"  

    HeaderStyle-BackColor = "green" AllowPaging ="True"   

    OnPageIndexChanging = "OnPaging" DataKeyNames = "Registration_Number,Schedule_ID" 
                   EmptyDataText="No record found." SelectedIndex="0" ForeColor="#333333" 
                   Caption="Candidates For BCAS Proforma Invoice" CaptionAlign="Top" >

   <Columns>

    <asp:TemplateField>

        <HeaderTemplate>

                                                                  <asp:CheckBox ID="chkAll" runat="server" 

                                       onclick="checkAllRecon();" />

        </HeaderTemplate> 

        <ItemTemplate>

            <asp:CheckBox ID="chk" runat="server"/>

        </ItemTemplate>

    </asp:TemplateField> 

    <%--<asp:BoundField ItemStyle-Width = "150px" DataField = "Registration_Number" HeaderText = "Regd. No">

<ItemStyle Width="150px"></ItemStyle>
       </asp:BoundField>--%>
       
       <asp:TemplateField HeaderText="Regd. No">
          <%-- <EditItemTemplate>
               <asp:TextBox ID="TextBox1" runat="server" Text='<%# Bind("Registration_Number") %>'></asp:TextBox>
           </EditItemTemplate>--%>
           <ItemTemplate>
               <asp:HyperLink ID="Label1" NavigateUrl='<%# Bind("Registration_Number","~/Forms/DetailsForms/BCAS_ViewDetails.aspx?Regd_No={0}") %>' 
                   runat="server" Target="_blank"  Text='<%# Bind("Registration_Number") %>'></asp:HyperLink>
           </ItemTemplate>
           <ItemStyle Width="100px" />
       </asp:TemplateField>

       <%--<asp:TemplateField HeaderText="Candidate_Name">
           <EditItemTemplate>
               <asp:TextBox ID="TextBox1" runat="server" Text='<%# Bind("Candidate_Name") %>'></asp:TextBox>
           </EditItemTemplate>
           <ItemTemplate>
               <asp:HyperLink ID="Label1" NavigateUrl='<%# Bind("Candidate_Name","~/Forms/DetailsForms/BCAS_ViewDetails.aspx?asdf={0}&& regd_No={0}") %>' 
                   runat="server" Text='<%# Bind("Candidate_Name") %>'></asp:HyperLink>
           </ItemTemplate>
           <ItemStyle Width="150px" />
       </asp:TemplateField>--%>
       
     <asp:BoundField ItemStyle-Width = "250px" DataField = "Candidate_Name" 

       HeaderText = "Name">

<ItemStyle Width="250px"></ItemStyle>
       </asp:BoundField>

    <asp:BoundField ItemStyle-Width = "50px" DataField = "Sex_Code" 

       HeaderText = "Sex">

<ItemStyle Width="50px"></ItemStyle>
       </asp:BoundField>
     
     
     <asp:BoundField ItemStyle-Width = "175px" DataField = "Designation" 

       HeaderText = "Designation">

<ItemStyle Width="175px"></ItemStyle>
       </asp:BoundField>
       
       
       <asp:BoundField ItemStyle-Width = "150px" DataField = "Qualification" 

       HeaderText = "Qualification">

<ItemStyle Width="150px"></ItemStyle>
       </asp:BoundField>
       
       
       <asp:BoundField ItemStyle-Width = "100px" DataField = "DOB" 

       HeaderText = "DOB">

<ItemStyle Width="100px"></ItemStyle>
       </asp:BoundField>
       
       <asp:BoundField ItemStyle-Width = "100px" DataField = "Mobile_No" 

       HeaderText = "Mobile No">

<ItemStyle Width="100px"></ItemStyle>
       </asp:BoundField>
       
       
       <asp:BoundField ItemStyle-Width = "150px" DataField = "BCAS_Approval_Status" 

       HeaderText = "BCASApprovalStatus">

<ItemStyle Width="150px"></ItemStyle>
       </asp:BoundField>
     
     <asp:BoundField ItemStyle-Width = "150px" DataField = "Organisation_Name" 

       HeaderText = "Organisation">

<ItemStyle Width="150px"></ItemStyle>
       </asp:BoundField>
       
       <asp:BoundField ItemStyle-Width = "100px" DataField = "Schedule_ID" 

       HeaderText = "ScheduleID" >

<ItemStyle Width="100px"></ItemStyle>
       </asp:BoundField>    
           <asp:BoundField ItemStyle-Width = "100px" DataField = "Demand_Note_ID" 

       HeaderText = "DemandNoteID" >

<ItemStyle Width="100px"></ItemStyle>
       </asp:BoundField> 

      <%-- <asp:HyperLinkField HeaderText="Candidate" 
           NavigateUrl="~/Forms/DetailsForms/Default.aspx" Text="asdf" />
      --%>    

   </Columns> 

        <FooterStyle BackColor="#990000" />

<HeaderStyle BackColor="#990000" ForeColor="White"></HeaderStyle>

   <AlternatingRowStyle BackColor="#FFFFCC"  />

</asp:GridView> 

<asp:HiddenField ID="hfCount" runat="server" Value = "0" />

               <asp:Label ID="lbl_error" runat="server"></asp:Label>

     

    </div>
            
            </td>
    </tr>
    <tr>
        <td width="30%" colspan="2" style="width: 100%" >   
           <asp:hiddenfield runat="server" id="hffilename" />
    <asp:hiddenfield runat="server" id="hffilepath" /></td>
    </tr>
    <tr>
        <td colspan="2" align="center">
            <%-- [PHASE 2 | ITEM G] Upload-audit list visible only for ADMIN/FINANCE. --%>
            <asp:Panel ID="pnlUploadedFiles" runat="server" Visible="false" Width="95%">
                <asp:Label ID="lblUploadedFilesHeading" runat="server" Font-Bold="true" ForeColor="#990000" Text="Uploaded Reconciliation Files"></asp:Label>
                <br />
                <asp:GridView ID="gvUploadedFiles" runat="server" AutoGenerateColumns="False" Width="100%" CellPadding="4" ForeColor="#333333" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvUploadedFiles_PageIndexChanging" OnRowCommand="gvUploadedFiles_RowCommand" DataKeyNames="BatchID">
                    <Columns>
                        <asp:BoundField DataField="BatchID" HeaderText="Batch ID" />
                        <asp:BoundField DataField="UploadedFileName" HeaderText="File Name" />
                        <asp:BoundField DataField="UploadedAt" HeaderText="Upload Date/Time" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" />
                        <asp:BoundField DataField="UploadedBy" HeaderText="Uploaded By" />
                        <asp:BoundField DataField="BatchStatus" HeaderText="Status" />
                        <asp:BoundField DataField="TotalRows" HeaderText="Total" />
                        <asp:BoundField DataField="SuccessfulRows" HeaderText="Successful" />
                        <asp:BoundField DataField="FailedRows" HeaderText="Failed" />
                        <asp:BoundField DataField="DuplicateRows" HeaderText="Duplicate" />
                        <asp:BoundField DataField="RefundRows" HeaderText="Refund" />
                        <asp:BoundField DataField="AmountMismatchRows" HeaderText="Mismatch" />
                        <asp:TemplateField HeaderText="Original File">
                            <ItemTemplate>
                                <asp:LinkButton ID="lnkDownloadOriginal" runat="server" CommandName="DownloadOriginal" CommandArgument='<%# Eval("BatchID") %>' Text="Download"></asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <HeaderStyle BackColor="#990000" ForeColor="White" />
                    <AlternatingRowStyle BackColor="#FFFFCC" />
                </asp:GridView>
            </asp:Panel>
        </td>
    </tr>
    <tr>
        <td width="30%" colspan="2" style="width: 100%" align="center"  >
          
            <asp:Button ID="btnUploadData" runat="server" OnClientClick = "return ValidateFormFields();" onclick="btnUploadData_Click" 
                Text="Upload Data" />

            &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
             <asp:Button ID="btnCancel" runat="server" Text="Reset" OnClick="btnCancel_Click" />
           
             &nbsp;&nbsp;&nbsp;&nbsp;&nbsp;
            <asp:button id="btndownload" runat="server" text="Download Refund File" 
            visible="false" onclick="btndownload_Click" />
           </td>
    </tr>
    </table>
</asp:Content>

