using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MedicalReimbursement.Services
{
    public class ReportReimbursementService
    {
        private readonly DataContext db;

        public ReportReimbursementService(DataContext db)
        {
            this.db = db;
        }

        public List<ReimbursementReportItem> GetReportData(string startDate, string endDate)
        {
            DateTime start;
            DateTime end;

            if (DateTime.TryParse(startDate, out var parsedStart))
            {
                start = parsedStart.Date;
            }
            else
            {
                start = DateTime.Now.Day >= 6
                    ? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 6)
                    : new DateTime(DateTime.Now.Year, DateTime.Now.Month, 6).AddMonths(-1);
            }

            if (DateTime.TryParse(endDate, out var parsedEnd))
            {
                end = parsedEnd.Date.AddDays(1).AddTicks(-1);
            }
            else
            {
                end = DateTime.Now.Day >= 6
                    ? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 5).AddMonths(1).AddDays(1).AddTicks(-1)
                    : new DateTime(DateTime.Now.Year, DateTime.Now.Month, 5).AddDays(1).AddTicks(-1);
            }

            var rawDetails = db.ReimbursementDetail
                .AsNoTracking()
                .Include(d => d.Reimbursement)
                    .ThenInclude(r => r.Employee)
                        .ThenInclude(e => e.Division)
                .Include(d => d.Patient)
                .Include(d => d.MedicalProvider)
                .Include(d => d.CostCode)
                .Where(d => d.Reimbursement != null
                            && d.Reimbursement.ReceiptFileDate != null
                            && d.Reimbursement.ReceiptFileDate >= start
                            && d.Reimbursement.ReceiptFileDate <= end
                            && !d.IsDeleted)
                .ToList();

            var result = rawDetails.Select(item =>
            {
                var row = new ReimbursementReportItem
                {
                    Id = item.Id,
                    ReimbursementId = item.ReimbursementId,
                    ReimbursementNo = item.Reimbursement?.ReimbursementNo ?? "-",
                    ReceiptDate = (item.InvoiceDate != default && item.InvoiceDate > new DateTime(1900, 1, 1))
                        ? item.InvoiceDate
                        : (item.ReceiptFileDate ?? item.Reimbursement?.ReceiptFileDate),
                    ReceiptFileDate = item.ReceiptFileDate ?? item.Reimbursement?.ReceiptFileDate,
                    InvoiceDate = item.InvoiceDate,
                    EmployeeCode = (item.Reimbursement?.Employee != null && item.Reimbursement.Employee.EmployeeNo != null)
                        ? item.Reimbursement.Employee.EmployeeNo.ToString()
                        : "-",
                    EmployeeName = item.Reimbursement?.Employee != null
                        ? item.Reimbursement.Employee.EmployeeName
                        : "-",
                    Division = (item.Reimbursement?.Employee != null && item.Reimbursement.Employee.Division != null)
                        ? item.Reimbursement.Employee.Division.Name
                        : "-",
                    PatientName = item.Patient != null
                        ? item.Patient.Name
                        : (item.Reimbursement?.Employee != null ? item.Reimbursement.Employee.EmployeeName : "-"),
                    CostCode = !string.IsNullOrWhiteSpace(item.CostCode?.Code) ? item.CostCode.Code : "-",
                    CostCodeDescription = !string.IsNullOrWhiteSpace(item.CostCode?.Description) ? item.CostCode.Description : "-"
                };

                decimal amt = (item.ApprovedAmount.HasValue && item.ApprovedAmount.Value > 0)
                    ? item.ApprovedAmount.Value
                    : item.Amount;

                row.Nominal = amt;

                string costCode = (item.CostCode?.Code ?? "").Trim().ToUpper();
                string costDesc = (item.CostCode?.Description ?? "").ToUpper();
                string providerName = (item.MedicalProvider?.Name ?? "").ToUpper();
                string desc = (item.Description ?? "").ToUpper();

                bool isGlasses = costCode == "G" || costCode == "F" || costCode == "LENS"
                              || costDesc.Contains("KACAMATA") || costDesc.Contains("GLASS")
                              || desc.Contains("FRAME") || desc.Contains("LENS") || desc.Contains("GLASSES") || desc.Contains("KACAMATA");

                bool isInpatient = costCode == "H" || costCode == "I" || costCode == "R"
                                || costDesc.Contains("INPATIENT") || costDesc.Contains("RAWAT INAP")
                                || desc.Contains("INPATIENT") || desc.Contains("RAWAT INAP");

                if (isGlasses)
                {
                    if (costCode == "F" || desc.Contains("FRAME")) row.GlassesFrame = amt;
                    else row.GlassesLens = amt;
                }
                else if (isInpatient)
                {
                    if (providerName.Contains("MIRACLE")) row.InpatientMiracle = amt;
                    else if (providerName.Contains("PUTRA MEDIKA") || providerName.Contains("PM")) row.InpatientPM = amt;
                    else if (providerName.Contains("RS")) row.InpatientRS = amt;
                    else row.InpatientReimbur = amt;
                }
                else
                {
                    if (providerName.Contains("IHC")) row.OutpatientIHC = amt;
                    else if (providerName.Contains("MIRACLE")) row.OutpatientMiracle = amt;
                    else if (desc.Contains("RECOM")) row.OutpatientRecom = amt;
                    else row.OutpatientMedical = amt;
                }

                row.TotalGlasses = row.GlassesFrame + row.GlassesLens;

                row.TotalOutpatient = row.OutpatientIHC
                                    + row.OutpatientMiracle
                                    + row.OutpatientRecom
                                    + row.OutpatientMedical;

                row.TotalInpatient = row.InpatientMiracle
                                   + row.InpatientRS
                                   + row.InpatientReimbur
                                   + row.InpatientPM;

                row.TotalPayToEmployee = row.TotalGlasses
                                       + row.OutpatientMedical
                                       + row.InpatientReimbur;

                row.TotalPayByCompany = row.OutpatientIHC
                                      + row.OutpatientMiracle
                                      + row.OutpatientRecom
                                      + row.InpatientPM
                                      + row.InpatientMiracle
                                      + row.InpatientRS;

                return row;
            })
            // SORT PRIMARILY BY REIMBURSEMENT NUMBER TO MATCH PRINT DOCUMENTATION
            .OrderBy(r => r.ReimbursementNo)
            .ThenBy(r => r.ReceiptDate)
            .ThenBy(r => r.InvoiceDate)
            .ToList();

            return result;
        }

        public byte[] GenerateExcelReport(string startDate, string endDate)
        {
            var reportRows = GetReportData(startDate, endDate);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Recap Reimbursement");

                string[] headers = new string[]
                {
                    "Receipt Date",
                    "NIK",
                    "Employee",
                    "Division",
                    "Patient Name",
                    "Cost Code",
                    "Nominal"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    ws.Cell(1, i + 1).Value = headers[i];
                }

                var headerRange = ws.Range(1, 1, 1, headers.Length);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#E9ECEF");
                headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                int currentRow = 2;
                foreach (var item in reportRows)
                {
                    ws.Cell(currentRow, 1).Value = item.ReceiptDate.HasValue ? item.ReceiptDate.Value.ToString("yyyy-MM-dd") : "-";
                    ws.Cell(currentRow, 2).Value = item.EmployeeCode;
                    ws.Cell(currentRow, 3).Value = item.EmployeeName;
                    ws.Cell(currentRow, 4).Value = item.Division;
                    ws.Cell(currentRow, 5).Value = item.PatientName;
                    ws.Cell(currentRow, 6).Value = item.CostCode;
                    ws.Cell(currentRow, 7).Value = item.Nominal;

                    ws.Cell(currentRow, 7).Style.NumberFormat.Format = "#,##0.00";

                    var rowRange = ws.Range(currentRow, 1, currentRow, headers.Length);
                    rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                    currentRow++;
                }

                ws.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }
    }
}