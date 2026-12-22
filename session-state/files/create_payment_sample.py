from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.worksheet.table import Table, TableStyleInfo

output = r"D:\BCAS\BCAS\session-state\files\BCAS_PaymentRecords_Sample.xlsx"

workbook = Workbook()
sheet = workbook.active
sheet.title = "PaymentRecords"

headers = [
    "Biller Name", "Debit Type", "Narration", "Pay Mode", "Product Code",
    "BD Ref No", "OurID", "Transaction ID", "Ref 2", "Ref 3", "Ref 4",
    "Created On", "Gross Amount (Rs.Ps)", "Charges (Rs.Ps)",
    "Service Tax (Rs.Ps)", "Surcharge (Rs.Ps)", "TDS (Rs.Ps)", "Amount"
]

rows = [
    ["NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD5IR714Q5O94", "8383440", "20251209-10220990", "100039", "BCAS01", "100039", "09/12/2025", "14160.00", "0.00", "0.00", "0.00", "0.00", "14160.00"],
    ["NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD51Q214QASPH", "8383867", "20251209-10220991", "100054", "BCAS01", "100054", "09/12/2025", "2655.00", "0.00", "0.00", "0.00", "0.00", "2655.00"],
    ["NIELITPGI", "NA", "NA", "NODALNEFT", "DIRECT", "CHD52R314QBX9M", "8384001", "20251210-10221002", "100055", "BCAS01", "100055", "10/12/2025", "5000.00", "0.00", "0.00", "0.00", "0.00", "5000.00"]
]

sheet.append(headers)
for row in rows:
    sheet.append(row)

header_fill = PatternFill("solid", fgColor="1F4E78")
header_font = Font(color="FFFFFF", bold=True)
for cell in sheet[1]:
    cell.fill = header_fill
    cell.font = header_font
    cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)

sheet.row_dimensions[1].height = 32
sheet.freeze_panes = "A2"
sheet.auto_filter.ref = "A1:R4"

widths = [18, 12, 12, 14, 14, 18, 12, 20, 12, 12, 12, 14, 20, 16, 18, 16, 12, 14]
for index, width in enumerate(widths, start=1):
    sheet.column_dimensions[chr(64 + index)].width = width

amount_column = sheet.column_dimensions["R"]
amount_column.width = 14

for row in sheet.iter_rows(min_row=2, max_row=4, min_col=13, max_col=18):
    for cell in row:
        cell.number_format = "0.00"

for row in sheet.iter_rows(min_row=2, max_row=4, min_col=1, max_col=18):
    for cell in row:
        cell.alignment = Alignment(vertical="center")

table = Table(displayName="PaymentRecordsTable", ref="A1:R4")
table.tableStyleInfo = TableStyleInfo(
    name="TableStyleMedium2",
    showFirstColumn=False,
    showLastColumn=False,
    showRowStripes=True,
    showColumnStripes=False
)
sheet.add_table(table)

sheet.sheet_properties.pageSetUpPr.fitToPage = True
sheet.page_setup.orientation = "landscape"
sheet.page_setup.fitToWidth = 1
sheet.page_setup.fitToHeight = 0

workbook.save(output)
print(output)
