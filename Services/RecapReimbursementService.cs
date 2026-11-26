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
    public class ReimbursementRecapService
    {
        private readonly DataContext db;

        public ReimbursementRecapService(DataContext db)
        {
            this.db = db;
        }

        public List<RecapReimbursement> GetReportData(string startDate, string endDate)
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

            // 1. Ambil seluruh data detail reimbursement dalam rentang tanggal
            var rawDetails = db.ReimbursementDetail
                .AsNoTracking()
                .Include(d => d.Reimbursement)
                    .ThenInclude(r => r.Employee)
                        .ThenInclude(e => e.Division)
                .Include(d => d.MedicalProvider)
                .Include(d => d.CostCode)
                .Where(d => d.Reimbursement != null
                            && d.Reimbursement.ReceiptFileDate != null
                            && d.Reimbursement.ReceiptFileDate >= start
                            && d.Reimbursement.ReceiptFileDate <= end
                            && !d.IsDeleted)
                .ToList();

            // 2. Akumulasi dan Kelompokkan Langsung berdasarkan Karyawan (NIK / Name / Division)
            var recapResult = rawDetails
                .GroupBy(d => new
                {
                    EmployeeCode = (d.Reimbursement?.Employee != null && d.Reimbursement.Employee.EmployeeNo != null)
                        ? d.Reimbursement.Employee.EmployeeNo.ToString()
                        : "-",
                    EmployeeName = d.Reimbursement?.Employee != null
                        ? d.Reimbursement.Employee.EmployeeName
                        : "-",
                    Division = (d.Reimbursement?.Employee != null && d.Reimbursement.Employee.Division != null)
                        ? d.Reimbursement.Employee.Division.Name
                        : "-"
                })
                .Select(g =>
                {
                    var row = new RecapReimbursement
                    {
                        Id = Guid.NewGuid(),
                        EmployeeCode = g.Key.EmployeeCode,
                        EmployeeName = g.Key.EmployeeName,
                        Division = g.Key.Division,
                        ReceiptFileDate = g.Max(x => x.ReceiptFileDate ?? x.Reimbursement?.ReceiptFileDate)
                    };

                    foreach (var item in g)
                    {
                        decimal amt = item.ApprovedAmount ?? item.Amount;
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
                            if (costCode == "F" || desc.Contains("FRAME")) row.GlassesFrame += amt;
                            else row.GlassesLens += amt;
                        }
                        else if (isInpatient)
                        {
                            if (providerName.Contains("MIRACLE")) row.InpatientMiracle += amt;
                            else if (providerName.Contains("PUTRA MEDIKA") || providerName.Contains("PM")) row.InpatientPM += amt;
                            else if (providerName.Contains("RS")) row.InpatientRS += amt;
                            else row.InpatientReimbur += amt;
                        }
                        else
                        {
                            if (providerName.Contains("IHC")) row.OutpatientIHC += amt;
                            else if (providerName.Contains("MIRACLE")) row.OutpatientMiracle += amt;
                            else if (desc.Contains("RECOM")) row.OutpatientRecom += amt;
                            else row.OutpatientMedical += amt;
                        }
                    }

                    // Hitung Subtotal dan Grand Total untuk setiap Karyawan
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
                .OrderBy(r => r.EmployeeCode)
                .ToList();

            return recapResult;
        }

        public byte[] GenerateExcelReport(string startDate, string endDate)
        {
            var reportRows = GetReportData(startDate, endDate);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add("Reimbursement Recap");

                ws.Cell(1, 1).Value = "NIK";
                ws.Cell(1, 2).Value = "Employee";
                ws.Cell(1, 3).Value = "Division";

                ws.Range(1, 4, 1, 6).Merge().Value = "Glasses";
                ws.Range(1, 7, 1, 11).Merge().Value = "Outpatient";
                ws.Range(1, 12, 1, 16).Merge().Value = "Inpatient";
                ws.Cell(1, 17).Value = "Total Pay to Employee";
                ws.Cell(1, 18).Value = "Total Pay by Company";

                string[] subHeaders = new string[] {
                    "NIK", "Employee", "Division",
                    "Frame", "Glasses", "Total Glasses",
                    "IHC", "Miracle", "Recom", "Medical", "Total Outpatient",
                    "PM", "Miracle", "Inpatient / RS", "Reimbur", "Total Inpatient",
                    "Total Pay to Employee", "Total Pay by Company"
                };

                for (int i = 0; i < subHeaders.Length; i++)
                {
                    ws.Cell(2, i + 1).Value = subHeaders[i];
                }

                var headerRange = ws.Range(1, 1, 2, 18);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#E9ECEF");
                headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                int currentRow = 3;
                foreach (var item in reportRows)
                {
                    ws.Cell(currentRow, 1).Value = item.EmployeeCode;
                    ws.Cell(currentRow, 2).Value = item.EmployeeName;
                    ws.Cell(currentRow, 3).Value = item.Division;

                    ws.Cell(currentRow, 4).Value = item.GlassesFrame;
                    ws.Cell(currentRow, 5).Value = item.GlassesLens;
                    ws.Cell(currentRow, 6).Value = item.TotalGlasses;

                    ws.Cell(currentRow, 7).Value = item.OutpatientIHC;
                    ws.Cell(currentRow, 8).Value = item.OutpatientMiracle;
                    ws.Cell(currentRow, 9).Value = item.OutpatientRecom;
                    ws.Cell(currentRow, 10).Value = item.OutpatientMedical;
                    ws.Cell(currentRow, 11).Value = item.TotalOutpatient;

                    ws.Cell(currentRow, 12).Value = item.InpatientPM;
                    ws.Cell(currentRow, 13).Value = item.InpatientMiracle;
                    ws.Cell(currentRow, 14).Value = item.InpatientRS;
                    ws.Cell(currentRow, 15).Value = item.InpatientReimbur;
                    ws.Cell(currentRow, 16).Value = item.TotalInpatient;

                    ws.Cell(currentRow, 17).Value = item.TotalPayToEmployee;
                    ws.Cell(currentRow, 18).Value = item.TotalPayByCompany;

                    ws.Range(currentRow, 4, currentRow, 18).Style.NumberFormat.Format = "#,##0.00";
                    ws.Range(currentRow, 1, currentRow, 18).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    ws.Range(currentRow, 1, currentRow, 18).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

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