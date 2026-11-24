using MedicalReimbursement.Services;
using ClosedXML.Excel;
using DevExpress.SpreadsheetSource;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NPOI.HPSF;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using MedicalReimbursement.Cache;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MedicalReimbursement.Services
{
    public class ReimbursementRequestService
    {
        private readonly DataContext db;
        private readonly CacheService cacheService;
        private readonly DataRoleService dataRoleServices;

        private enum GlassesClaimType
        {
            None,
            Frame,
            Lens
        }

        private sealed class GlassesClaimDetail
        {
            public ReimbursementDetailResource Detail { get; set; }
            public GlassesClaimType ClaimType { get; set; }
        }

        private sealed class ExistingGlassesClaim
        {
            public DateTime InvoiceDate { get; set; }
            public string ReimbursementNo { get; set; }
            public GlassesClaimType ClaimType { get; set; }
            public decimal Amount { get; set; }
        }

        public ReimbursementRequestService(DataContext db, CacheService cacheService, DataRoleService dataRoleServices)
        {
            this.db = db;
            this.cacheService = cacheService;
            this.dataRoleServices = dataRoleServices;
        }

        public object GetList(DataSourceLoadOptions loadOptions, string userId)
        {
            var query = db.GetQuery<Reimbursement>();

            var userRole = dataRoleServices.GetUserDataRole(userId, "HR");

            if (userRole.RoleType != "admin")
            {
                var allowedDeptIds = dataRoleServices.GetAllowedDepartmentIds(userId);
                var allowedEmployeeIds = dataRoleServices.GetAllowedEmployeeIds(userId);
                var myEmployeeId = dataRoleServices.GetEmployeeIdByUserIds(userId);
                if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
                {
                    query = query.Where(x => (x.Employee != null && x.Employee.DepartmentId.HasValue && allowedDeptIds.Contains(x.Employee.DepartmentId.Value))
                                          || (x.EmployeeId.HasValue && allowedEmployeeIds.Contains(x.EmployeeId.Value))
                                          || (x.EmployeeId.HasValue && myEmployeeId.Contains(x.EmployeeId.Value)));
                }
                else
                {
                    query = query.Where(x => false);
                }
            }

            var data = query.Select(x => new ReimbursementResource
            {
                Id = x.Id,
                ReimbursementNo = x.ReimbursementNo,
                ReimbursementDate = x.ReimbursementDate,
                InvoiceDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted)
                    .OrderBy(d => d.InvoiceDate)
                    .Select(d => (DateTime?)d.InvoiceDate)
                    .FirstOrDefault(),
                EmployeeId = x.Employee.Id,
                EmployeeCode = x.Employee.EmployeeNo,
                EmployeeName = x.Employee.EmployeeName,
                Directorate = x.Employee.Directorate.Name,
                DirectorateId = x.Employee.DirectorateId,
                Division = x.Employee.Division.Name,
                Department = x.Employee.Department.Name,
                Amount = x.Amount,

                ApprovedAmount = x.ApprovedAmount != 0
                ? x.ApprovedAmount
                : (db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted)
                    .Sum(d => (decimal?)d.ApprovedAmount) ?? 0),

                ReceiptFileDate = x.ReceiptFileDate ?? db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.ReceiptFileDate != null)
                    .OrderByDescending(d => d.ReceiptFileDate)
                    .Select(d => d.ReceiptFileDate)
                    .FirstOrDefault(),

                DiagnoseDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.DiagnoseDate != null)
                    .OrderByDescending(d => d.DiagnoseDate)
                    .Select(d => d.DiagnoseDate)
                    .FirstOrDefault(),

                VerificationDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationDate != null)
                    .OrderByDescending(d => d.VerificationDate)
                    .Select(d => d.VerificationDate)
                    .FirstOrDefault(),

                VerificationStatus = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted)
                    .Count() == 0 ? "Pending" :
                    db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationStatus == "Approved" && (d.DiagnoseStatus == "Approved" || d.DiagnoseStatus == null))
                        .Count() == db.GetQuery<ReimbursementDetail>().Where(d => d.ReimbursementId == x.Id && !d.IsDeleted).Count() ? "Approved" :
                    db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && (d.VerificationStatus == "Rejected" || d.DiagnoseStatus == "Rejected"))
                        .Count() == db.GetQuery<ReimbursementDetail>().Where(d => d.ReimbursementId == x.Id && !d.IsDeleted).Count() ? "Rejected" :
                    (db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationStatus == "Approved" && (d.DiagnoseStatus == "Approved" || d.DiagnoseStatus == null))
                        .Count() > 0 &&
                     db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && (d.VerificationStatus == "Rejected" || d.DiagnoseStatus == "Rejected"))
                        .Count() > 0) ? "Partially Approved" :
                    "Pending",

                DocStatus = x.DocStatus
            });

            return DataSourceLoader.Load(data, loadOptions);
        }

        public ReimbursementResource Get(Guid? Id)
        {
            var data = db.GetQuery<Reimbursement>()
                .Where(x => x.Id == Id)
                .Select(x => new ReimbursementResource
                {
                    Id = x.Id,
                    ReimbursementNo = x.ReimbursementNo,
                    ReimbursementDate = x.ReimbursementDate,
                    EmployeeId = x.EmployeeId,
                    EmployeeCode = x.Employee.EmployeeNo,
                    EmployeeName = x.Employee.EmployeeName,
                    Directorate = x.Employee.Directorate.Name,
                    DirectorateId = x.Employee.DirectorateId,
                    Division = x.Employee.Division.Name,
                    Department = x.Employee.Department.Name,
                    Amount = x.Amount,
                    ApprovedAmount = x.ApprovedAmount,
                    ApprovalStatus = x.ApprovalStatus,
                    ApprovalStatusText = x.ApprovalStatus == 0 ? "Draft" :
                        x.ApprovalStatus == 1 ? "Submitted" :
                        x.ApprovalStatus == 2 ? "Approved" :
                        x.ApprovalStatus == 3 ? "Rejected" : "Unknown",
                    ApprovalConfigurationId = x.ApprovalConfigurationId,
                    ApprovalRequestId = x.ApprovalRequestId,
                    InvoiceDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted)
                    .OrderBy(d => d.InvoiceDate)
                    .Select(d => (DateTime?)d.InvoiceDate)
                    .FirstOrDefault(),
                    DiagnoseDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.DiagnoseDate != null)
                    .OrderByDescending(d => d.DiagnoseDate)
                    .Select(d => d.DiagnoseDate)
                    .FirstOrDefault(),
                    VerificationDate = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationDate != null)
                    .OrderByDescending(d => d.VerificationDate)
                    .Select(d => d.VerificationDate)
                    .FirstOrDefault(),
                    VerificationStatus = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted)
                    .Count() == 0 ? "Pending" :
                    db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationStatus == "Approved" && (d.DiagnoseStatus == "Approved" || d.DiagnoseStatus == null))
                        .Count() == db.GetQuery<ReimbursementDetail>().Where(d => d.ReimbursementId == x.Id && !d.IsDeleted).Count() ? "Approved" :
                    db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && (d.VerificationStatus == "Rejected" || d.DiagnoseStatus == "Rejected"))
                        .Count() == db.GetQuery<ReimbursementDetail>().Where(d => d.ReimbursementId == x.Id && !d.IsDeleted).Count() ? "Rejected" :
                    (db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.VerificationStatus == "Approved" && (d.DiagnoseStatus == "Approved" || d.DiagnoseStatus == null))
                        .Count() > 0 &&
                     db.GetQuery<ReimbursementDetail>()
                        .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && (d.VerificationStatus == "Rejected" || d.DiagnoseStatus == "Rejected"))
                        .Count() > 0) ? "Partially Approved" :
                    "Pending",
                    ReceiptFileDate = x.ReceiptFileDate ?? db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == x.Id && !d.IsDeleted && d.ReceiptFileDate != null)
                    .OrderByDescending(d => d.ReceiptFileDate)
                    .Select(d => d.ReceiptFileDate)
                    .FirstOrDefault(),
                    DocStatus = x.DocStatus,
                    DateCreated = x.DateCreated,
                    DateUpdated = x.DateUpdated,
                    CreatedBy = x.CreatedBy,
                    UpdatedBy = x.UpdatedBy
                })
                .FirstOrDefault();
            return data;
        }

        public List<ReimbursementDetailResource> GetPrint(Guid? Id)
        {
            var rawData = db.GetQuery<ReimbursementDetail>()
                            .Include(x => x.MedicalProvider)
                            .Include(x => x.Reimbursement)
                                .ThenInclude(r => r.Employee)
                                    .ThenInclude(e => e.Division)
                            .Include(x => x.Reimbursement)
                                .ThenInclude(r => r.Employee)
                                    .ThenInclude(e => e.Department)
                            .Include(x => x.Patient)
                                .ThenInclude(p => p.FamilyRelation)
                            .Include(x => x.CostCode)
                            .Include(x => x.Diagnose)
                            .Where(x => x.ReimbursementId == Id)
                            .OrderBy(x => x.DateCreated)
                            .ToList();

            var data = rawData.Select(x => new ReimbursementDetailResource
            {
                Id = x.Id,
                ReimbursementId = x.ReimbursementId,
                MedicalProviderId = x.MedicalProviderId,
                InvoiceNumber = x.InvoiceNumber,
                InvoiceDate = x.InvoiceDate,
                PatientId = x.PatientId,
                CostCodeId = x.CostCodeId,
                Amount = x.Amount,
                ApprovedAmount = x.ApprovedAmount,
                Description = x.Description,
                Remark = x.Remark,
                DiagnoseId = x.DiagnoseId,
                DiagnoseName = x.Diagnose?.Name ?? "",
                DiagnoseRemark = x.DiagnoseRemark,
                DiagnoseStatus = x.DiagnoseStatus,
                DiagnoseBy = x.DiagnoseBy,
                DiagnoseReject = x.DiagnoseReject,
                DiagnoseDate = x.DiagnoseDate,
                VerificationStatus = x.VerificationStatus,
                VerificationBy = x.VerificationBy,
                VerificationDate = x.VerificationDate,
                RejectReason = x.RejectReason,
                AttachmentName = x.AttachmentName,
                AttachmentPath = x.AttachmentPath,
                ProviderName = x.MedicalProvider?.Name ?? "",
                ReimbursementNo = x.Reimbursement?.ReimbursementNo ?? "",
                EmployeeCode = x.Reimbursement?.Employee?.EmployeeNo ?? "",
                EmployeeName = x.Reimbursement?.Employee?.EmployeeName ?? "",

                EmployeeDivision = x.Reimbursement?.Employee?.Division?.Name ?? "",
                EmployeeDepartment = x.Reimbursement?.Employee?.Department?.Name ?? "",

                PatientName = x.Patient?.Name ?? "",
                CostCode = x.CostCode?.Code ?? "",
                PatientCode = x.Patient?.FamilyRelation?.Code ?? " "
            }).ToList();

            foreach (var item in data) EnrichDetail(item);
            return data;
        }

        public void ClearCahce(string Prefix, string key, float expired)
        {
            var cacheExpired = DateTimeOffset.Now.AddMinutes(expired);
            var res = new List<ReimbursementDetailResource>();
            cacheService.SetData(Prefix + key, res, cacheExpired);
        }

        public void SetCache(Guid Id, string Prefix, string key, float expired)
        {
            var cacheExpired = DateTimeOffset.Now.AddMinutes(expired);
            var rawData = db.GetQuery<ReimbursementDetail>()
                .Include(x => x.MedicalProvider)
                .Include(x => x.Reimbursement)
                    .ThenInclude(r => r.Employee)
                        .ThenInclude(e => e.Division)
                .Include(x => x.Reimbursement)
                    .ThenInclude(r => r.Employee)
                        .ThenInclude(e => e.Department)
                .Include(x => x.Patient)
                    .ThenInclude(p => p.FamilyRelation)
                .Include(x => x.CostCode)
                .Include(x => x.Diagnose)
                .Where(x => x.ReimbursementId == Id)
                .OrderBy(x => x.DateCreated)
                .ToList();

            var data = rawData.Select(x => new ReimbursementDetailResource
            {
                Id = x.Id,
                ReimbursementId = x.ReimbursementId,
                MedicalProviderId = x.MedicalProviderId,
                InvoiceNumber = x.InvoiceNumber,
                InvoiceDate = x.InvoiceDate,
                PatientId = x.PatientId,
                CostCodeId = x.CostCodeId,
                Amount = x.Amount,
                ApprovedAmount = x.ApprovedAmount,
                Description = x.Description,
                Remark = x.Remark,
                DiagnoseId = x.DiagnoseId,
                DiagnoseName = x.Diagnose?.Name ?? "",
                ClinicDiagnose = x.ClinicDiagnose,
                DiagnoseRemark = x.DiagnoseRemark,
                DiagnoseStatus = x.DiagnoseStatus,
                DiagnoseBy = x.DiagnoseBy,
                DiagnoseReject = x.DiagnoseReject,
                DiagnoseDate = x.DiagnoseDate,
                VerificationStatus = x.VerificationStatus,
                VerificationBy = x.VerificationBy,
                VerificationDate = x.VerificationDate,
                RejectReason = x.RejectReason,
                AttachmentName = x.AttachmentName,
                AttachmentPath = x.AttachmentPath,
                ProviderName = x.MedicalProvider?.Name ?? "",
                ReimbursementNo = x.Reimbursement?.ReimbursementNo ??   "",
                EmployeeCode = x.Reimbursement?.Employee?.EmployeeNo ?? "",
                EmployeeName = x.Reimbursement?.Employee?.EmployeeName ?? " ",
                EmployeeDivision = x.Reimbursement?.Employee?.Division?.Name ?? "",
                EmployeeDepartment = x.Reimbursement?.Employee?.Department?.Name ?? "",
                PatientName = x.Patient?.Name ?? "",
                CostCode = x.CostCode?.Code ?? "",
                PatientCode = x.Patient?.FamilyRelation?.Code ?? ""
            }).ToList();

            foreach (var item in data)
            {
                EnrichDetail(item);
            }

            cacheService.SetData(Prefix + key, data, cacheExpired);
        }

        public object GetDetailRequest(string Prefix, string key)
        {
            List<ReimbursementDetailResource> cacheData = cacheService.GetData<List<ReimbursementDetailResource>>(Prefix + key);
            return cacheData ?? new List<ReimbursementDetailResource>();
        }

        private List<ReimbursementDetailResource> GetCachedDetails(string prefix, string key)
        {
            return cacheService.GetData<List<ReimbursementDetailResource>>(prefix + key) ?? new List<ReimbursementDetailResource>();
        }

        private void SetCachedDetails(string prefix, string key, List<ReimbursementDetailResource> details)
        {
            cacheService.SetData(prefix + key, details, DateTimeOffset.Now.AddMinutes(60));
        }

        private static GlassesClaimType GetGlassesClaimType(string code, string description)
        {
            var cleanCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            var desc = (description ?? string.Empty).ToUpperInvariant();

            if (cleanCode == "F" || cleanCode == "FRAME" || desc.Contains("FRAME"))
            {
                return GlassesClaimType.Frame;
            }

            if (cleanCode == "LENS" || cleanCode == "LENSA" || desc.Contains("LENS") || desc.Contains("LENSA"))
            {
                return GlassesClaimType.Lens;
            }

            if (cleanCode == "G" || cleanCode == "KACAMATA" || desc.Contains("KACAMATA"))
            {
                if (desc.Contains("FRAME")) return GlassesClaimType.Frame;
                if (desc.Contains("LENS") || desc.Contains("LENSA")) return GlassesClaimType.Lens;
            }
            return GlassesClaimType.None;
        }

        private static string FormatReimbursementNo(string reimbursementNo)
        {
            return string.IsNullOrWhiteSpace(reimbursementNo) ? string.Empty : $" ({reimbursementNo})";
        }

        private static DateTime GetGlassesClaimDate(ReimbursementResource res, ReimbursementDetailResource detail)
        {
            return (detail.InvoiceDate == DateTime.MinValue ? res.ReimbursementDate : detail.InvoiceDate).Date;
        }

        private string ResolveEmployeeCode(ReimbursementResource res)
        {
            if (!res.EmployeeCode.IsEmpty())
                return res.EmployeeCode;

            if (res.EmployeeId.IsGuidNotEmpty())
                return db.GetQuery<Employee>()
                    .Where(x => x.Id == res.EmployeeId)
                    .Select(x => x.EmployeeNo)
                    .FirstOrDefault();

            return string.Empty;
        }

        private void AddValidationError(ProcessResultResource result, string message)
        {
            result.Status = "Failed";
            result.Messages.Add(message);
        }

        private void ValidateResource(ReimbursementResource res, List<ReimbursementDetailResource> details, ProcessResultResource result)
        {
            if (res.EmployeeId.IsGuidEmpty()) AddValidationError(result, "Employee cannot be empty.");
            if (res.ReimbursementDate == DateTime.MinValue) AddValidationError(result, "Reimbursement date cannot be empty.");
            if (details == null || !details.Any()) AddValidationError(result, "Reimbursement detail cannot be empty.");

            if (result.Status != "Failed") ValidateGlassesBenefit(res, details, result);

            if (result.Status != "Failed" && details != null)
            {
                foreach (var detail in details)
                {
                    if (detail.InvoiceDate.Date < DateTime.Now.Date.AddDays(-30))
                    {
                        AddValidationError(result, "Gagal: Tanggal kwitansi tidak boleh lebih dari 30 hari dari masa pengajuan.");
                        return;
                    }

                    if (detail.PatientId.HasValue && detail.PatientId.Value != Guid.Empty)
                    {
                        var patient = db.GetQuery<EmployeeFamily>()
                                        .Include(x => x.FamilyRelation)
                                        .FirstOrDefault(x => x.Id == detail.PatientId.Value);

                        if (patient != null && patient.FamilyRelation != null)
                        {
                            string relationCode = (patient.FamilyRelation.Code ?? "").Trim().ToUpper();

                            if (relationCode == "CH")
                            {
                                if (patient.BirthDate.HasValue)
                                {
                                    DateTime today = DateTime.Today;
                                    int age = today.Year - patient.BirthDate.Value.Year;
                                    if (patient.BirthDate.Value.Date > today.AddYears(-age))
                                    {
                                        age--;
                                    }
                                    if (age > 21)
                                    {
                                        if (result.Status != "Failed")
                                        {
                                            result.Status = "Warning";
                                        }

                                        detail.Remark = $"Catatan: Anak sudah berusia di atas 21 tahun.";

                                        string warningMsg = $"Peringatan: Anak berumur di atas 21 tahun";

                                        if (!result.Messages.Contains(warningMsg))
                                        {
                                            result.Messages.Add(warningMsg);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void ValidateDetail(ReimbursementDetailResource res, ProcessResultResource result)
        {
            if (res.MedicalProviderId.IsGuidEmpty()) AddValidationError(result, "Medical provider cannot be empty.");
            if (res.InvoiceDate == DateTime.MinValue) AddValidationError(result, "Invoice date cannot be empty.");
            if (res.Amount <= 0) AddValidationError(result, "Amount must be greater than 0.");
        }

        private decimal GetConsumedOutpatientAmount(Guid employeeId, int fiscalYear, Guid? excludeReimbursementId)
        {
            var query = db.GetQuery<ReimbursementDetail>()
                .Where(x => x.Reimbursement.EmployeeId == employeeId && x.Reimbursement.ApprovalStatus != 3);

            if (excludeReimbursementId.IsGuidNotEmpty())
            {
                query = query.Where(x => x.ReimbursementId != excludeReimbursementId);
            }

            return query
                .Select(x => new
                {
                    x.InvoiceDate,
                    x.Reimbursement.ReimbursementDate,
                    x.VerificationStatus,
                    x.Amount,
                    x.ApprovedAmount,
                    CostCode = x.CostCode.Code
                })
                .ToList()
                .Where(x =>
                {
                    var claimDate = x.InvoiceDate == DateTime.MinValue ? x.ReimbursementDate : x.InvoiceDate;
                    if (claimDate == DateTime.MinValue) claimDate = DateTime.Now;
                    return claimDate.Year == fiscalYear;
                })
                .Where(x => !string.Equals(x.VerificationStatus, "Rejected", StringComparison.OrdinalIgnoreCase))
                .Where(x =>
                {
                    var cleanCode = (x.CostCode ?? string.Empty).Trim().ToUpperInvariant();
                    return cleanCode == "D";
                })
                .Sum(x => x.ApprovedAmount ?? x.Amount);
        }

        private GlassesBenefitConfig GetActiveGlassesBenefitConfig()
        {
            return db.GetQuery<GlassesBenefitConfig>()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.DateUpdated)
                .ThenByDescending(x => x.DateCreated)
                .FirstOrDefault();
        }

        private List<GlassesClaimDetail> GetGlassesClaimDetails(List<ReimbursementDetailResource> details)
        {
            var costCodeIds = details.Where(x => x.CostCodeId.IsGuidNotEmpty()).Select(x => x.CostCodeId.Value).Distinct().ToList();
            var costCodes = db.GetQuery<CostCode>().Where(x => costCodeIds.Contains(x.Id)).Select(x => new { x.Id, x.Code, x.Description }).ToDictionary(x => x.Id);

            return details.Select(x =>
            {
                costCodes.TryGetValue(x.CostCodeId ?? Guid.Empty, out var costCode);
                return new GlassesClaimDetail
                {
                    Detail = x,
                    ClaimType = GetGlassesClaimType(costCode?.Code ?? x.CostCode, costCode?.Description)
                };
            }).Where(x => x.ClaimType != GlassesClaimType.None).ToList();
        }

        private List<ExistingGlassesClaim> GetExistingGlassesClaims(Guid? employeeId, Guid? reimbursementId)
        {
            var query = db.GetQuery<ReimbursementDetail>()
                .Where(x => x.Reimbursement.EmployeeId == employeeId && x.Reimbursement.ApprovalStatus != 3 && x.VerificationStatus == "Approved");

            if (reimbursementId.IsGuidNotEmpty())
            {
                query = query.Where(x => x.ReimbursementId != reimbursementId);
            }

            return query
                .Select(x => new
                {
                    x.InvoiceDate,
                    x.Reimbursement.ReimbursementNo,
                    CostCode = x.CostCode.Code,
                    CostDescription = x.CostCode.Description,
                    Amount = x.ApprovedAmount ?? x.Amount
                })
                .ToList()
                .Select(x => new ExistingGlassesClaim
                {
                    InvoiceDate = x.InvoiceDate,
                    ReimbursementNo = x.ReimbursementNo,
                    ClaimType = GetGlassesClaimType(x.CostCode, x.CostDescription),
                    Amount = x.Amount
                })
                .Where(x => x.ClaimType != GlassesClaimType.None)
                .ToList();
        }

        private void ValidateGlassesBenefit(ReimbursementResource res, List<ReimbursementDetailResource> details, ProcessResultResource result)
        {
            var glassesDetails = GetGlassesClaimDetails(details);
            if (!glassesDetails.Any()) return;

            var config = GetActiveGlassesBenefitConfig();
            if (config == null)
            {
                AddValidationError(result, "Active Glasses Benefit Config not found in database.");
                return;
            }

            var existingClaims = GetExistingGlassesClaims(res.EmployeeId, res.Id);

            var frameStartPeriod = res.ReimbursementDate.AddYears(-config.FramePeriodYears);

            var consumedFrame = existingClaims
                .Where(x => x.ClaimType == GlassesClaimType.Frame && x.InvoiceDate >= frameStartPeriod)
                .Sum(x => x.Amount);

            var frameRemaining = config.FrameLimit - consumedFrame;
            if (frameRemaining < 0) frameRemaining = 0;

            var currentFrames = glassesDetails.Where(x => x.ClaimType == GlassesClaimType.Frame).ToList();
            if (currentFrames.Count > 2)
            {
                AddValidationError(result, "Gagal: Anda tidak boleh mengajukan lebih dari 1 klaim Frame dalam satu pengajuan.");
                return;
            }

            int totalFrameClaimed = existingClaims.Count(x => x.ClaimType == GlassesClaimType.Frame && x.InvoiceDate >= frameStartPeriod) + currentFrames.Count;

            if (totalFrameClaimed > 2)
            {
                AddValidationError(result, $"Gagal: Jatah klaim Frame Anda sudah habis (maksimal 2 kali dalam {config.FramePeriodYears} tahun terakhir).");
                return;
            }

            bool hasClaimedFrame = existingClaims.Any(x => x.ClaimType == GlassesClaimType.Frame && x.InvoiceDate >= frameStartPeriod);
            if (hasClaimedFrame && currentFrames.Any())
            {
                AddValidationError(result, $"Gagal: Anda sudah mengklaim Frame dalam {config.FramePeriodYears} tahun terakhir. Jatah habis.");
                return;
            }

            foreach (var claim in currentFrames)
            {
                if (claim.Detail.Amount > frameRemaining)
                {
                    if (result.Status != "Failed") result.Status = "Warning";
                    claim.Detail.ApprovedAmount = frameRemaining > 0 ? frameRemaining : 0;
                    claim.Detail.Remark = $"Plafon Frame tidak cukup. Sisa budget: {frameRemaining:N0} dari batas {config.FrameLimit:N0}.";

                    if (!result.Messages.Contains($"Peringatan: {claim.Detail.Remark}"))
                        result.Messages.Add($"Peringatan: {claim.Detail.Remark}");

                    frameRemaining = 0;
                }
                else
                {
                    frameRemaining -= claim.Detail.Amount;
                    claim.Detail.ApprovedAmount = claim.Detail.Amount;
                }
            }

            var lensStartPeriod = res.ReimbursementDate.AddYears(-config.LensPeriodYears);

            var consumedLens = existingClaims
                .Where(x => x.ClaimType == GlassesClaimType.Lens && x.InvoiceDate >= lensStartPeriod)
                .Sum(x => x.Amount);

            var lensRemaining = config.LensLimit - consumedLens;
            if (lensRemaining < 0) lensRemaining = 0;

            var currentLenses = glassesDetails.Where(x => x.ClaimType == GlassesClaimType.Lens).ToList();

            if (currentLenses.Count > 1)
            {
                AddValidationError(result, "Gagal: Anda tidak boleh mengajukan lebih dari 1 klaim Lensa dalam satu pengajuan.");
                return;
            }

            bool hasClaimedLens = existingClaims.Any(x => x.ClaimType == GlassesClaimType.Lens && x.InvoiceDate >= lensStartPeriod);
            if (hasClaimedLens && currentLenses.Any())
            {
                AddValidationError(result, $"Gagal: Anda sudah mengklaim Lensa dalam {config.LensPeriodYears} tahun terakhir. Jatah habis.");
                return;
            }

            foreach (var claim in currentLenses)
            {
                if (claim.Detail.Amount > lensRemaining)
                {
                    if (result.Status != "Failed") result.Status = "Warning";
                    claim.Detail.ApprovedAmount = lensRemaining > 0 ? lensRemaining : 0;
                    claim.Detail.Remark = $"Plafon Lensa tidak cukup. Sisa budget: {lensRemaining:N0} dari batas {config.LensLimit:N0}.";

                    if (!result.Messages.Contains($"Peringatan: {claim.Detail.Remark}"))
                        result.Messages.Add($"Peringatan: {claim.Detail.Remark}");

                    lensRemaining = 0;
                }
                else
                {
                    lensRemaining -= claim.Detail.Amount;
                    claim.Detail.ApprovedAmount = claim.Detail.Amount;
                }
            }
        }

        private ReimbursementDetailResource EnrichDetail(ReimbursementDetailResource detail)
        {
            var provider = db.GetQuery<MedicalProvider>().Where(x => x.Id == detail.MedicalProviderId).Select(x => x.Name).FirstOrDefault();
            var costCode = db.GetQuery<CostCode>().Where(x => x.Id == detail.CostCodeId).Select(x => x.Code).FirstOrDefault();

            detail.ProviderName = provider;
            detail.CostCode = costCode;

            if (detail.PatientId.HasValue && detail.PatientId.Value != Guid.Empty)
            {
                var patient = db.GetQuery<EmployeeFamily>()
                                .Where(x => x.Id == detail.PatientId)
                                .Select(x => new { x.Name, Code = x.FamilyRelation.Code })
                                .FirstOrDefault();

                detail.PatientName = patient?.Name;
                detail.PatientCode = patient?.Code;
            }
            else
            {
                var employeeName = db.GetQuery<Reimbursement>()
                                     .Where(x => x.Id == detail.ReimbursementId)
                                     .Select(x => x.Employee.EmployeeName)
                                     .FirstOrDefault();

                detail.PatientName = employeeName ?? detail.EmployeeName;
                detail.PatientCode = "Self";
            }

            if (detail.DiagnoseId.HasValue && detail.DiagnoseId.Value != Guid.Empty)
            {
                detail.DiagnoseName = db.GetQuery<Diagnose>().Where(x => x.Id == detail.DiagnoseId).Select(x => x.Name).FirstOrDefault();
            }

            return detail;
        }

        private ReimbursementDetail CreateDetailModel(ReimbursementDetailResource detail, Guid reimbursementId)
        {
            return new ReimbursementDetail
            {
                ReimbursementId = reimbursementId,
                MedicalProviderId = detail.MedicalProviderId,
                InvoiceNumber = detail.InvoiceNumber,
                InvoiceDate = detail.InvoiceDate,
                PatientId = detail.PatientId,
                CostCodeId = detail.CostCodeId,
                Amount = detail.Amount,
                Description = detail.Description,
                ApprovedAmount = detail.ApprovedAmount ?? detail.Amount,
                Remark = detail.Remark,
                AttachmentName = detail.AttachmentName,
                AttachmentPath = detail.AttachmentPath,
                DiagnoseId = detail.DiagnoseId,
                ClinicDiagnose = detail.ClinicDiagnose,
                DiagnoseRemark = detail.DiagnoseRemark,
                DiagnoseStatus = string.IsNullOrEmpty(detail.DiagnoseStatus) ? "Pending" : detail.DiagnoseStatus,
                DiagnoseBy = detail.DiagnoseBy,
                DiagnoseReject = detail.DiagnoseReject,
                DiagnoseDate = detail.DiagnoseDate,
                VerificationStatus = string.IsNullOrEmpty(detail.VerificationStatus) ? "Pending" : detail.VerificationStatus,
                VerificationBy = detail.VerificationBy,
                VerificationDate = detail.VerificationDate,
                RejectReason = detail.RejectReason,
                DateCreated = DateTime.Now
            };
        }

        private string GenerateReimbursementNo(DateTime date, Guid employeeId, Dictionary<string, int> seqTracker = null)
        {
            if (date == DateTime.MinValue) date = DateTime.Now;
            string yearMonth = date.ToString("yyMM");

            var employee = db.GetQuery<Employee>()
                             .Include(x => x.Grade)
                             .FirstOrDefault(x => x.Id == employeeId);

            string prefix = "GEN";

            if (!string.IsNullOrWhiteSpace(employee?.Grade?.CodeCl))
            {
                prefix = employee.Grade.CodeCl.Trim();
            }

            string prefixKey = $"{prefix}{yearMonth}";

            if (seqTracker != null && seqTracker.ContainsKey(prefixKey))
            {
                seqTracker[prefixKey]++;
                return $"{prefixKey}{seqTracker[prefixKey]:D4}";
            }
            var lastRecord = db.GetQuery<Reimbursement>()
                               .Where(x => x.ReimbursementDate.Year == date.Year
                                        && x.ReimbursementDate.Month == date.Month
                                        && x.ReimbursementNo.StartsWith(prefixKey))
                               .OrderByDescending(x => x.ReimbursementNo)
                               .FirstOrDefault();

            int nextNumber = 1;
            if (lastRecord != null && !string.IsNullOrEmpty(lastRecord.ReimbursementNo))
            {
                if (lastRecord.ReimbursementNo.Length >= 4)
                {
                    string lastDigits = lastRecord.ReimbursementNo.Substring(lastRecord.ReimbursementNo.Length - 4);
                    if (int.TryParse(lastDigits, out int lastSeq))
                    {
                        nextNumber = lastSeq + 1;
                    }
                }
            }

            if (seqTracker != null)
            {
                seqTracker[prefixKey] = nextNumber;
            }

            return $"{prefixKey}{nextNumber:D4}";
        }

        public ProcessResultResource AddDetail(ReimbursementDetailResource _res, List<IFormFile> files, string prefix, string key)
        {
            var result = new ProcessResultResource();
            ValidateDetail(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    if (files != null && files.Count > 0)
                    {
                        var rootPath = Path.Combine(Directory.GetCurrentDirectory(), "Upload", "MedicalReimbursement", "Details");
                        if (!Directory.Exists(rootPath)) Directory.CreateDirectory(rootPath);
                        var uniqueFileName = Guid.NewGuid().ToString("N") + ".pdf";

                        MergeAndSaveMultipleFiles(files, rootPath, uniqueFileName);

                        _res.AttachmentName = "Merged_Kwitansi.pdf";
                        _res.AttachmentPath = Path.Combine("Details", uniqueFileName).Replace("\\", "/");
                    }

                    var details = GetCachedDetails(prefix, key);
                    if (_res.Id == Guid.Empty) _res.Id = Guid.NewGuid();
                    if (string.IsNullOrEmpty(_res.DiagnoseStatus)) _res.DiagnoseStatus = "Pending";
                    if (string.IsNullOrEmpty(_res.VerificationStatus)) _res.VerificationStatus = "Pending";
                    details.Add(EnrichDetail(_res));
                    SetCachedDetails(prefix, key, details);
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }
            return result;
        }

        public ProcessResultResource UpdateDetail(ReimbursementDetailResource _res, List<IFormFile> files, string prefix, string key)
        {
            var result = new ProcessResultResource();
            ValidateDetail(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var details = GetCachedDetails(prefix, key);

                    var cachedTarget = details.FirstOrDefault(x => x.Id == _res.Id)
                                    ?? details.FirstOrDefault(x => x.Id.ToString().Equals(_res.Id.ToString(), StringComparison.OrdinalIgnoreCase));

                    if (cachedTarget == null)
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Detail data not found in cache.");
                        return result;
                    }

                    string existingAttachmentName = cachedTarget.AttachmentName;
                    string existingAttachmentPath = cachedTarget.AttachmentPath;

                    if (files != null && files.Count > 0)
                    {
                        var rootPath = Path.Combine(Directory.GetCurrentDirectory(), "Upload", "MedicalReimbursement", "Details");
                        if (!Directory.Exists(rootPath)) Directory.CreateDirectory(rootPath);

                        var uniqueFileName = Guid.NewGuid().ToString("N") + ".pdf";
                        MergeAndSaveMultipleFiles(files, rootPath, uniqueFileName);

                        cachedTarget.AttachmentName = "Merged_Kwitansi.pdf";
                        cachedTarget.AttachmentPath = Path.Combine("Details", uniqueFileName).Replace("\\", "/");
                    }
                    else
                    {
                        cachedTarget.AttachmentName = existingAttachmentName;
                        cachedTarget.AttachmentPath = existingAttachmentPath;
                    }
                    cachedTarget.MedicalProviderId = _res.MedicalProviderId;
                    cachedTarget.InvoiceNumber = _res.InvoiceNumber;
                    cachedTarget.InvoiceDate = _res.InvoiceDate;
                    cachedTarget.PatientId = _res.PatientId;
                    cachedTarget.CostCodeId = _res.CostCodeId;
                    cachedTarget.Amount = _res.Amount;
                    cachedTarget.Description = _res.Description;
                    cachedTarget.DiagnoseId = _res.DiagnoseId;
                    cachedTarget.ClinicDiagnose = _res.ClinicDiagnose;
                    if (!string.IsNullOrEmpty(_res.DiagnoseRemark))
                    {
                        cachedTarget.DiagnoseRemark = _res.DiagnoseRemark;
                    }
                    EnrichDetail(cachedTarget);
                    SetCachedDetails(prefix, key, details);
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }

            return result;
        }

        public ProcessResultResource DeleteDetail(Guid? id, string prefix, string key)
        {
            var result = new ProcessResultResource();
            var details = GetCachedDetails(prefix, key);
            var target = details.FirstOrDefault(x => x.Id == id);

            if (target != null)
            {
                details.Remove(target);
                SetCachedDetails(prefix, key, details);
            }

            return result;
        }

        public ProcessResultResource Create(ReimbursementResource _res, string userId, string prefix, string key)
        {
            var result = new ProcessResultResource();
            var details = GetCachedDetails(prefix, key);
            ValidateResource(_res, details, result);

            using var transaction = db.Database.BeginTransaction();
            if (result.Status == "Success" || result.Status == "Warning")
            {
                try
                {
                    var model = new Reimbursement
                    {
                        ReimbursementNo = _res.ReimbursementNo.IsEmpty()
                            ? GenerateReimbursementNo(_res.ReimbursementDate, _res.EmployeeId.GetValueOrDefault())
                            : _res.ReimbursementNo,
                        ReimbursementDate = _res.ReimbursementDate,
                        EmployeeId = _res.EmployeeId,
                        Amount = details.Sum(x => x.Amount),
                        ApprovalStatus = _res.ApprovalStatus,
                        ApprovalConfigurationId = _res.ApprovalConfigurationId,
                        ApprovalRequestId = _res.ApprovalRequestId,
                        DocStatus = _res.DocStatus.IsEmpty() ? "Draft" : _res.DocStatus
                    };

                    db.Create(model, userId);

                    foreach (var item in details)
                    {
                        db.Create(CreateDetailModel(item, model.Id), userId);
                    }

                    var employee = db.Employee.Find(_res.EmployeeId);
                    var fiscalYear = _res.ReimbursementDate == DateTime.MinValue ? DateTime.Now.Year.ToString() : _res.ReimbursementDate.Year.ToString();
                    var existingLimit = db.GetQuery<ReimbursementLimit>().FirstOrDefault(x => x.EmployeeId == _res.EmployeeId && x.FiscalYear == fiscalYear);

                    if (existingLimit == null && employee != null)
                    {
                        var newLimit = new ReimbursementLimit
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = employee.Id,
                            FiscalYear = fiscalYear,
                            RemainingLimit = employee.YearlyBudget,
                            DateCreated = DateTime.Now,
                            DateUpdated = DateTime.Now,
                            CreatedBy = userId,
                            UpdatedBy = userId
                        };
                        db.Create(newLimit, userId);
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    result.DocId = model.Id;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }

            return result;
        }

        public ProcessResultResource Update(ReimbursementResource _res, string userId, string prefix, string key)
        {
            var result = new ProcessResultResource();
            var details = GetCachedDetails(prefix, key);
            ValidateResource(_res, details, result);

            using var transaction = db.Database.BeginTransaction();
            if (result.Status == "Success" || result.Status == "Warning")
            {
                try
                {
                    var model = db.Reimbursement.Find(_res.Id);
                    if (model == null)
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Data not found.");
                        return result;
                    }

                    model.ReimbursementDate = _res.ReimbursementDate;
                    model.EmployeeId = _res.EmployeeId;
                    model.Amount = details.Sum(x => x.Amount);
                    model.ApprovalConfigurationId = _res.ApprovalConfigurationId;
                    model.ApprovalRequestId = _res.ApprovalRequestId;
                    model.DocStatus = _res.DocStatus.IsEmpty() ? model.DocStatus : _res.DocStatus;
                    db.Update(model, userId);

                    var oldDetails = db.GetQuery<ReimbursementDetail>().Where(x => x.ReimbursementId == model.Id).ToList();

                    foreach (var oldDetail in oldDetails)
                    {
                        db.Delete<ReimbursementDetail>(oldDetail.Id, userId);
                    }

                    foreach (var item in details)
                    {
                        db.Create(CreateDetailModel(item, model.Id), userId);
                    }

                    var employee = db.Employee.Find(_res.EmployeeId);
                    var fiscalYear = _res.ReimbursementDate == DateTime.MinValue ? DateTime.Now.Year.ToString() : _res.ReimbursementDate.Year.ToString();
                    var existingLimit = db.GetQuery<ReimbursementLimit>().FirstOrDefault(x => x.EmployeeId == _res.EmployeeId && x.FiscalYear == fiscalYear);

                    if (existingLimit == null && employee != null)
                    {
                        var newLimit = new ReimbursementLimit
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = employee.Id,
                            FiscalYear = fiscalYear,
                            RemainingLimit = employee.YearlyBudget,
                            DateCreated = DateTime.Now,
                            DateUpdated = DateTime.Now,
                            CreatedBy = userId,
                            UpdatedBy = userId
                        };
                        db.Create(newLimit, userId);
                    }

                    db.SaveChanges();
                    transaction.Commit();
                    result.DocId = model.Id;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }

            return result;
        }

        public ProcessResultResource Delete(Guid? id, string userId)
        {
            var result = new ProcessResultResource();
            using var transaction = db.Database.BeginTransaction();
            try
            {
                if (id == null || id == Guid.Empty)
                    throw new Exception("Pilih data yang ingin dihapus.");

                var reimbursement = db.Reimbursement.Find(id);
                if (reimbursement == null)
                    throw new Exception("Data reimbursement tidak ditemukan.");

                var details = db.GetQuery<ReimbursementDetail>().Where(x => x.ReimbursementId == id).ToList();
                foreach (var detail in details)
                {
                    db.Delete<ReimbursementDetail>(detail.Id, userId);
                }

                var attachments = db.GetQuery<ReimbursementAttachment>().Where(x => x.ReimbursementId == id).ToList();
                foreach (var att in attachments)
                {
                    db.Delete<ReimbursementAttachment>(att.Id, userId);
                }

                db.Delete<Reimbursement>(id, userId);

                db.SaveChanges();
                transaction.Commit();
                result.Status = "Success";
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                transaction.Rollback();
            }
            return result;
        }

        public ProcessResultResource ConfirmDetail(Guid? detailId, decimal ApprovedAmount, string userId)
        {
            var result = new ProcessResultResource();

            if (detailId.IsGuidEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Detail id cannot be empty.");
                return result;
            }

            using var transaction = db.Database.BeginTransaction();
            try
            {
                var detail = db.ReimbursementDetail
                    .Include(i => i.CostCode)
                    .Include(i => i.Reimbursement)
                    .FirstOrDefault(x => x.Id == detailId);

                if (detail == null)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement detail not found.");
                    return result;
                }

                if (string.Equals(detail.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    result.Status = "Success";
                    result.DocId = detail.ReimbursementId;
                    result.Messages.Add("Detail already verified.");
                    return result;
                }

                detail.ApprovedAmount = ApprovedAmount;
                var reimbursement = detail.Reimbursement;
                if (reimbursement == null)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement not found for detail.");
                    return result;
                }

                var employee = db.Employee.Find(reimbursement.EmployeeId);
                var finalAmount = detail.ApprovedAmount ?? detail.Amount;
                var cleanCode = detail.CostCode?.Code?.Trim().ToUpperInvariant() ?? string.Empty;

                string[] glassesCodes = { "GLASSES", "FRAME", "LENS", "KACAMATA" };

                if (finalAmount > 0 && glassesCodes.Contains(cleanCode))
                {
                    var lastGlassesClaim = db.ReimbursementDetail
                        .Where(d => d.Reimbursement.EmployeeId == employee.Id
                                    && d.Id != detail.Id
                                    && d.VerificationStatus == "Approved"
                                    && d.CostCode != null
                                    && glassesCodes.Contains(d.CostCode.Code.ToUpper()))
                        .OrderByDescending(d => d.InvoiceDate)
                        .FirstOrDefault();

                    if (lastGlassesClaim != null)
                    {
                        var nextEligibleDate = lastGlassesClaim.InvoiceDate.AddMonths(12);
                        if (nextEligibleDate > reimbursement.ReimbursementDate)
                        {
                            transaction.Rollback();
                            result.Status = "Failed";
                            result.Messages.Add($"Employee is not yet eligible for glasses reimbursement. Next eligible date: {nextEligibleDate:yyyy-MM-dd}");
                            return result;
                        }
                    }
                }

                detail.VerificationStatus = "Approved";
                detail.VerificationBy = userId;
                detail.RejectReason = null;
                db.Update(detail, userId);

                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
                result.DocId = reimbursement.Id;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }

            return result;
        }

        public ProcessResultResource RejectVerification(Guid? detailId, string reason, string userId)
        {
            var result = new ProcessResultResource();

            using var transaction = db.Database.BeginTransaction();
            try
            {
                if (detailId == null || detailId == Guid.Empty)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Detail id cannot be empty.");
                    return result;
                }

                if (string.IsNullOrWhiteSpace(reason))
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reason cannot be empty.");
                    return result;
                }

                var detail = db.ReimbursementDetail.Find(detailId);
                if (detail == null)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement detail not found.");
                    return result;
                }

                if (string.Equals(detail.DiagnoseStatus, "Pending", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(detail.DiagnoseStatus))
                {
                    result.Status = "Failed";
                    result.Messages.Add("Diagnose not found.");
                    transaction.Rollback();
                    return result;
                }

                detail.VerificationStatus = "Rejected";
                detail.VerificationBy = userId;
                detail.VerificationDate = DateTime.Now;
                detail.RejectReason = reason;
                db.Update(detail, userId);

                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
                result.DocId = detail.ReimbursementId;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }

            return result;
        }

        public ProcessResultResource ApproveDiagnose(Guid? detailId, Guid? diagnoseId, string userId)
        {
            var result = new ProcessResultResource();
            using var transaction = db.Database.BeginTransaction();

            try
            {
                if (detailId == null)
                    throw new Exception("Pilih detail kuitansi terlebih dahulu.");

                var detail = db.ReimbursementDetail.Find(detailId);
                if (detail == null)
                    throw new Exception("Data kuitansi tidak ditemukan.");

                if (diagnoseId != null && diagnoseId != Guid.Empty)
                {
                    detail.DiagnoseId = diagnoseId;
                }
                else if (detail.DiagnoseId == null || detail.DiagnoseId == Guid.Empty)
                {
                    throw new Exception("Data diagnosa tidak ditemukan pada kuitansi ini.");
                }

                detail.DiagnoseStatus = "Approved";
                detail.DiagnoseBy = userId;
                detail.DiagnoseDate = DateTime.Now;
                detail.DiagnoseReject = null;

                db.Update(detail, userId);
                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }

        public ProcessResultResource RejectDiagnose(Guid? detailId, string reason, string userId)
        {
            var result = new ProcessResultResource();
            using var transaction = db.Database.BeginTransaction();

            try
            {
                if (detailId == null)
                    throw new Exception("Data kuitansi tidak valid.");

                if (string.IsNullOrWhiteSpace(reason))
                    throw new Exception("Alasan wajib diisi.");

                var detail = db.ReimbursementDetail.Find(detailId);
                if (detail == null)
                    throw new Exception("Data kuitansi tidak ditemukan.");

                detail.DiagnoseStatus = "Rejected";
                detail.DiagnoseBy = userId;
                detail.DiagnoseDate = DateTime.Now;
                detail.DiagnoseReject = reason;

                db.Update(detail, userId);
                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }

        public ProcessResultResource ReimbursementLimit(ReimbursementResource _res, string userId, string prefix, string key)
        {
            if (_res.Id == Guid.Empty)
                return Create(_res, userId, prefix, key);

            return Update(_res, userId, prefix, key);
        }

        public object GetAttachment(Guid? reimbursementId)
        {
            if (reimbursementId.IsGuidEmpty())
            {
                return null;
            }

            var attachment = db.GetQuery<ReimbursementAttachment>()
                .Where(x => x.ReimbursementId == reimbursementId)
                .OrderByDescending(x => x.DateCreated)
                .Select(x => new
                {
                    x.Id,
                    x.ReimbursementId,
                    x.FileName,
                    x.FilePath,
                    x.FileType,
                    x.FileSize,
                    x.UploadedAt
                })
                .FirstOrDefault();

            return attachment;
        }

        public ProcessResultResource UploadSingleAttachment(Guid? reimbursementId, string originalFileName, string savedRelativePath, long fileSize, string userId)
        {
            var result = new ProcessResultResource();

            try
            {
                if (reimbursementId.IsGuidEmpty())
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement id cannot be empty.");
                    return result;
                }

                if (originalFileName.IsEmpty())
                {
                    result.Status = "Failed";
                    result.Messages.Add("File name cannot be empty.");
                    return result;
                }

                var ext = Path.GetExtension(originalFileName);
                if (!string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    result.Status = "Failed";
                    result.Messages.Add("Attachment must be PDF format.");
                    return result;
                }

                var reimbursementExists = db.GetQuery<Reimbursement>().Any(x => x.Id == reimbursementId);
                if (!reimbursementExists)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement data not found.");
                    return result;
                }

                using var transaction = db.Database.BeginTransaction();

                var existingAttachment = db.GetQuery<ReimbursementAttachment>()
                    .Where(x => x.ReimbursementId == reimbursementId)
                    .OrderByDescending(x => x.DateCreated)
                    .FirstOrDefault();

                if (existingAttachment != null)
                {
                    db.Delete<ReimbursementAttachment>(existingAttachment.Id, userId);
                }

                var newAttachment = new ReimbursementAttachment
                {
                    ReimbursementId = reimbursementId.Value,
                    FileName = originalFileName,
                    FilePath = savedRelativePath,
                    FileType = "PDF",
                    FileSize = fileSize,
                    UploadedAt = DateTime.Now
                };

                db.Create(newAttachment, userId);
                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
                result.DocId = newAttachment.Id;
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }

            return result;
        }

        public ReimbursementAttachment GetAttachmentEntity(Guid? reimbursementId)
        {
            if (reimbursementId.IsGuidEmpty())
            {
                return null;
            }

            return db.GetQuery<ReimbursementAttachment>()
                .Where(x => x.ReimbursementId == reimbursementId)
                .OrderByDescending(x => x.DateCreated)
                .FirstOrDefault();
        }

        private string UploadFile(IFormFile file, string rootPath, string folderName, string newFileName)
        {
            try
            {
                var directoryPath = Path.Combine(rootPath, folderName);
                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }

                var fullPath = Path.Combine(directoryPath, newFileName);
                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                return newFileName;
            }
            catch (Exception ex)
            {
                return "Error: " + ex.Message;
            }
        }

        public ProcessResultResource UploadReimbursementReq(string filePath, string clinicType, string userDesc)
        {
            var result = new ProcessResultResource();
            var uploadLogs = new List<object>();

            try
            {
                using (var workbook = new XLWorkbook(filePath))
                {
                    var worksheet = workbook.Worksheets.FirstOrDefault();
                    if (worksheet == null)
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Worksheet tidak ditemukan di dalam berkas Excel.");
                        return result;
                    }

                    if (clinicType == "MIRACLE")
                    {
                        uploadLogs = ProcessMiracle(worksheet, userDesc);
                    }
                    else if (clinicType == "PUTRA_MEDIKA")
                    {
                        uploadLogs = ProcessPutraMedika(worksheet, userDesc);
                    }
                    else
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Jenis klinik tidak dikenali.");
                        return result;
                    }
                }

                result.Status = "Success";
                if (uploadLogs != null)
                {
                    foreach (dynamic log in uploadLogs)
                    {
                        result.Messages.Add(log.message.ToString());
                    }
                }
                result.Messages.Add("Upload berkas tagihan berhasil diproses.");
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add("Terjadi kesalahan saat memproses data: " + ex.GetBaseException().Message);
            }

            return result;
        }

        private List<object> ProcessMiracle(IXLWorksheet ws, string userDesc)
        {
            var logs = new List<object>();
            int rowCount = ws.LastRowUsed()?.RowNumber() ?? 0;
            int logIndex = 1;
            var reimbursementMap = new Dictionary<Guid, Reimbursement>();
            var seqTracker = new Dictionary<string, int>();

            var provider = db.GetQuery<MedicalProvider>().FirstOrDefault(p => !p.IsDeleted && p.Name.ToLower().Contains("miracle"));
            if (provider == null)
            {
                provider = new MedicalProvider
                {
                    Id = Guid.NewGuid(),
                    Name = "RS Miracle",
                    DateCreated = DateTime.Now,
                    CreatedBy = userDesc,
                    IsDeleted = false
                };
                db.Insert(provider);
            }

            var defaultCostCode = db.GetQuery<CostCode>().FirstOrDefault(c => !c.IsDeleted && c.Code.ToUpper() == "D")
                               ?? db.GetQuery<CostCode>().FirstOrDefault(c => !c.IsDeleted);

            for (int row = 4; row <= rowCount; row++)
            {
                var noVal = ws.Cell(row, 1).GetString().Trim();
                if (string.IsNullOrEmpty(noVal)) continue;

                try
                {
                    DateTime invoiceDate = ws.Cell(row, 2).GetDateTime();
                    string employeeNik = ws.Cell(row, 4).GetString().Trim();
                    string employeeName = ws.Cell(row, 5).GetString().Trim();
                    string patientName = ws.Cell(row, 6).GetString().Trim();
                    string dxText = ws.Cell(row, 23).GetString().Trim();
                    decimal totalAmount = 0;
                    var totalCell = ws.Cell(row, 22);
                    if (!decimal.TryParse(totalCell.GetString().Trim(), out totalAmount))
                    {
                        for (int col = 9; col <= 21; col++)
                        {
                            if (decimal.TryParse(ws.Cell(row, col).GetString().Trim(), out decimal cVal))
                            {
                                totalAmount += cVal;
                            }
                        }
                    }

                    var employee = db.GetQuery<Employee>()
                        .FirstOrDefault(e => (!string.IsNullOrEmpty(employeeNik) && e.EmployeeNo.ToString() == employeeNik)
                                          || (!string.IsNullOrEmpty(employeeName) && e.EmployeeName.ToLower() == employeeName.ToLower()));

                    if (employee == null)
                    {
                        logs.Add(new { id = logIndex++, message = $"Baris {row}: Karyawan dengan NIK '{employeeNik}' atau Nama '{employeeName}' tidak ditemukan." });
                        continue;
                    }

                    if (!reimbursementMap.TryGetValue(employee.Id, out var reimbursement))
                    {
                        var reimbursementNo = GenerateReimbursementNo(invoiceDate, employee.Id, seqTracker);
                        reimbursement = new Reimbursement
                        {
                            Id = Guid.NewGuid(),
                            ReimbursementNo = reimbursementNo,
                            ReimbursementDate = invoiceDate != DateTime.MinValue ? invoiceDate : DateTime.Today,
                            EmployeeId = employee.Id,
                            Amount = 0,
                            ApprovalStatus = 0,
                            DocStatus = "Draft",
                            DateCreated = DateTime.Now,
                            CreatedBy = userDesc,
                            IsDeleted = false
                        };
                        db.Insert(reimbursement);
                        reimbursementMap[employee.Id] = reimbursement;
                    }

                    reimbursement.Amount += totalAmount;
                    db.Update(reimbursement, userDesc);
                    db.SaveChanges();

                    string targetPatientName = !string.IsNullOrEmpty(patientName) ? patientName : employee.EmployeeName;
                    var families = db.GetQuery<EmployeeFamily>()
                        .Include(f => f.FamilyRelation)
                        .Where(f => f.EmployeeId == employee.Id && !f.IsDeleted)
                        .ToList();

                    EmployeeFamily matchedPatient = null;
                    if (!string.IsNullOrEmpty(targetPatientName))
                    {
                        matchedPatient = families.FirstOrDefault(f => !string.IsNullOrEmpty(f.Name) && f.Name.Trim().Equals(targetPatientName.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (matchedPatient == null)
                        {
                            matchedPatient = families.FirstOrDefault(f => !string.IsNullOrEmpty(f.Name) &&
                                (f.Name.Trim().ToLower().Contains(targetPatientName.Trim().ToLower()) || targetPatientName.Trim().ToLower().Contains(f.Name.Trim().ToLower())));
                        }
                    }

                    if (matchedPatient == null && (string.IsNullOrEmpty(targetPatientName) || targetPatientName.Trim().Equals(employee.EmployeeName.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        matchedPatient = families.FirstOrDefault(f => f.FamilyRelation != null &&
                            (f.FamilyRelation.Code == "S" || f.FamilyRelation.Name.ToLower() == "self" || f.FamilyRelation.Name.ToLower() == "karyawan"));
                    }

                    if (matchedPatient == null)
                    {
                        bool isEmployeeSelf = string.IsNullOrEmpty(targetPatientName) || targetPatientName.Trim().Equals(employee.EmployeeName.Trim(), StringComparison.OrdinalIgnoreCase);
                        FamilyRelation relation = null;
                        if (isEmployeeSelf)
                        {
                            relation = db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code == "S" || r.Name.ToLower() == "self" || r.Name.ToLower() == "karyawan");
                            if (relation == null)
                            {
                                relation = new FamilyRelation { Id = Guid.NewGuid(), Code = "S", Name = "Self", Description = "Karyawan", MRFlag = true };
                                db.Insert(relation);
                            }
                        }
                        else
                        {
                            relation = db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code == "W" || r.Code == "CH")
                                    ?? db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code != "S")
                                    ?? db.GetQuery<FamilyRelation>().FirstOrDefault();
                        }

                        matchedPatient = new EmployeeFamily
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = employee.Id,
                            Name = !string.IsNullOrEmpty(targetPatientName) ? targetPatientName : employee.EmployeeName,
                            FamilyRelationId = relation?.Id,
                            DateCreated = DateTime.Now,
                            CreatedBy = userDesc,
                            IsDeleted = false
                        };
                        db.Insert(matchedPatient);
                        families.Add(matchedPatient);
                    }

                    var detail = new ReimbursementDetail
                    {
                        Id = Guid.NewGuid(),
                        ReimbursementId = reimbursement.Id,
                        MedicalProviderId = provider?.Id,
                        PatientId = matchedPatient?.Id,
                        CostCodeId = defaultCostCode?.Id,
                        InvoiceDate = invoiceDate,
                        Amount = totalAmount,
                        DiagnoseId = null,
                        DiagnoseStatus = "Pending",
                        ClinicDiagnose = string.IsNullOrWhiteSpace(dxText) ? null : dxText,
                        DiagnoseRemark = null,
                        Description = $"Pengobatan RS Miracle - {targetPatientName}",
                        DateCreated = DateTime.Now,
                        CreatedBy = userDesc,
                        IsDeleted = false
                    };

                    db.Insert(detail);

                    logs.Add(new { id = logIndex++, message = $"Baris {row}: {patientName} (Total: {totalAmount:N0}) berhasil disimpan." });
                }
                catch (Exception ex)
                {
                    logs.Add(new { id = logIndex++, message = $"Baris {row} gagal: {ex.Message}" });
                }
            }

            return logs;
        }

        private List<object> ProcessPutraMedika(IXLWorksheet ws, string userDesc)
        {
            var logs = new List<object>();
            int rowCount = ws.LastRowUsed()?.RowNumber() ?? 0;
            int logIndex = 1;
            var reimbursementMap = new Dictionary<Guid, Reimbursement>();
            var seqTracker = new Dictionary<string, int>();

            var provider = db.GetQuery<MedicalProvider>()
                .FirstOrDefault(p => !p.IsDeleted && (p.Name.ToLower().Contains("putra medika") || p.Name.ToLower().Contains("putera medika")));
            if (provider == null)
            {
                provider = new MedicalProvider
                {
                    Id = Guid.NewGuid(),
                    Name = "Klinik Putra Medika",
                    DateCreated = DateTime.Now,
                    CreatedBy = userDesc,
                    IsDeleted = false
                };
                db.Insert(provider);
            }

            var defaultCostCode = db.GetQuery<CostCode>().FirstOrDefault(c => !c.IsDeleted && c.Code.ToUpper() == "D")
                               ?? db.GetQuery<CostCode>().FirstOrDefault(c => !c.IsDeleted);

            for (int row = 5; row <= rowCount; row++)
            {
                var noVal = ws.Cell(row, 1).GetString().Trim();
                if (string.IsNullOrEmpty(noVal)) continue;

                try
                {
                    DateTime invoiceDate = ws.Cell(row, 2).GetDateTime();
                    string employeeNik = ws.Cell(row, 3).GetString().Trim();
                    string employeeName = ws.Cell(row, 4).GetString().Trim();
                    string familyName = ws.Cell(row, 5).GetString().Trim();
                    string diagnoseText = ws.Cell(row, 7).GetString().Trim();

                    decimal totalAmount = 0;
                    decimal.TryParse(ws.Cell(row, 9).GetString().Trim(), out totalAmount);
                    string keterangan = ws.Cell(row, 13).GetString().Trim();

                    var employee = db.GetQuery<Employee>()
                        .FirstOrDefault(e => (!string.IsNullOrEmpty(employeeNik) && e.EmployeeNo.ToString() == employeeNik)
                                          || (!string.IsNullOrEmpty(employeeName) && e.EmployeeName.ToLower() == employeeName.ToLower()));

                    if (employee == null)
                    {
                        logs.Add(new { id = logIndex++, message = $"Baris {row}: Karyawan dengan NIK '{employeeNik}' atau Nama '{employeeName}' tidak ditemukan." });
                        continue;
                    }

                    if (!reimbursementMap.TryGetValue(employee.Id, out var reimbursement))
                    {
                        var reimbursementNo = GenerateReimbursementNo(invoiceDate, employee.Id, seqTracker);
                        reimbursement = new Reimbursement
                        {
                            Id = Guid.NewGuid(),
                            ReimbursementNo = reimbursementNo,
                            ReimbursementDate = invoiceDate != DateTime.MinValue ? invoiceDate : DateTime.Today,
                            EmployeeId = employee.Id,
                            Amount = 0,
                            ApprovalStatus = 0,
                            DocStatus = "Draft",
                            DateCreated = DateTime.Now,
                            CreatedBy = userDesc,
                            IsDeleted = false
                        };
                        db.Insert(reimbursement);
                        reimbursementMap[employee.Id] = reimbursement;
                    }

                    reimbursement.Amount += totalAmount;
                    db.Update(reimbursement, userDesc);
                    db.SaveChanges();

                    string targetPatientName = !string.IsNullOrEmpty(familyName) ? familyName : employee.EmployeeName;
                    var families = db.GetQuery<EmployeeFamily>()
                        .Include(f => f.FamilyRelation)
                        .Where(f => f.EmployeeId == employee.Id && !f.IsDeleted)
                        .ToList();

                    EmployeeFamily matchedPatient = null;
                    if (!string.IsNullOrEmpty(targetPatientName))
                    {
                        matchedPatient = families.FirstOrDefault(f => !string.IsNullOrEmpty(f.Name) && f.Name.Trim().Equals(targetPatientName.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (matchedPatient == null)
                        {
                            matchedPatient = families.FirstOrDefault(f => !string.IsNullOrEmpty(f.Name) &&
                                (f.Name.Trim().ToLower().Contains(targetPatientName.Trim().ToLower()) || targetPatientName.Trim().ToLower().Contains(f.Name.Trim().ToLower())));
                        }
                    }

                    if (matchedPatient == null && (string.IsNullOrEmpty(targetPatientName) || targetPatientName.Trim().Equals(employee.EmployeeName.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        matchedPatient = families.FirstOrDefault(f => f.FamilyRelation != null &&
                            (f.FamilyRelation.Code == "EE" || f.FamilyRelation.Name.ToLower() == "self" || f.FamilyRelation.Name.ToLower() == "karyawan"));
                    }

                    if (matchedPatient == null)
                    {
                        bool isEmployeeSelf = string.IsNullOrEmpty(targetPatientName) || targetPatientName.Trim().Equals(employee.EmployeeName.Trim(), StringComparison.OrdinalIgnoreCase);
                        FamilyRelation relation = null;
                        if (isEmployeeSelf)
                        {
                            relation = db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code == "EE" || r.Name.ToLower() == "self" || r.Name.ToLower() == "karyawan");
                            if (relation == null)
                            {
                                relation = new FamilyRelation { Id = Guid.NewGuid(), Code = "EE", Name = "Self", Description = "Karyawan", MRFlag = true };
                                db.Insert(relation);
                            }
                        }
                        else
                        {
                            relation = db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code == "SP" || r.Code == "CH")
                                    ?? db.GetQuery<FamilyRelation>().FirstOrDefault(r => r.Code != "EE")
                                    ?? db.GetQuery<FamilyRelation>().FirstOrDefault();
                        }

                        matchedPatient = new EmployeeFamily
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = employee.Id,
                            Name = !string.IsNullOrEmpty(targetPatientName) ? targetPatientName : employee.EmployeeName,
                            FamilyRelationId = relation?.Id,
                            DateCreated = DateTime.Now,
                            CreatedBy = userDesc,
                            IsDeleted = false
                        };
                        db.Insert(matchedPatient);
                        families.Add(matchedPatient);
                    }

                    var detail = new ReimbursementDetail
                    {
                        Id = Guid.NewGuid(),
                        ReimbursementId = reimbursement.Id,
                        MedicalProviderId = provider?.Id,
                        PatientId = matchedPatient?.Id,
                        CostCodeId = defaultCostCode?.Id,
                        InvoiceDate = invoiceDate,
                        Amount = totalAmount,
                        DiagnoseId = null,
                        DiagnoseStatus = "Pending",
                        ClinicDiagnose = string.IsNullOrWhiteSpace(diagnoseText) ? null : diagnoseText,
                        DiagnoseRemark = null,
                        Remark = keterangan,
                        Description = string.IsNullOrEmpty(familyName) ? employeeName : $"{employeeName} ({familyName})",
                        DateCreated = DateTime.Now,
                        CreatedBy = userDesc,
                        IsDeleted = false
                    };

                    db.Insert(detail);

                    logs.Add(new { id = logIndex++, message = $"Baris {row}: {employeeName} berhasil disimpan." });
                }
                catch (Exception ex)
                {
                    logs.Add(new { id = logIndex++, message = $"Baris {row} gagal: {ex.Message}" });
                }
            }

            return logs;
        }

        private string MergeAndSaveMultipleFiles(List<IFormFile> files, string rootPath, string finalFileName)
        {
            var fullPath = Path.Combine(rootPath, finalFileName);

            using (PdfDocument outputDocument = new PdfDocument())
            {
                foreach (var file in files)
                {
                    if (file.Length == 0) continue;
                    var ext = Path.GetExtension(file.FileName).ToLower();

                    using (var ms = new MemoryStream())
                    {
                        file.CopyTo(ms);
                        ms.Position = 0;

                        if (ext == ".pdf")
                        {
                            using (PdfDocument inputDocument = PdfReader.Open(ms, PdfDocumentOpenMode.Import))
                            {
                                foreach (PdfPage page in inputDocument.Pages)
                                {
                                    outputDocument.AddPage(page);
                                }
                            }
                        }
                        else if (ext == ".jpg" || ext == ".jpeg" || ext == ".png")
                        {
                            PdfPage page = outputDocument.AddPage();
                            page.Size = PdfSharpCore.PageSize.A4;

                            using (XGraphics gfx = XGraphics.FromPdfPage(page))
                            {
                                using (XImage xImage = XImage.FromStream(() => new MemoryStream(ms.ToArray())))
                                {
                                    double width = page.Width.Point;
                                    double height = page.Height.Point;
                                    gfx.DrawImage(xImage, 0, 0, width, height);
                                }
                            }
                        }
                    }
                }
                outputDocument.Save(fullPath);
            }
            return finalFileName;
        }

        public object GetPendingDiagnoseList(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<ReimbursementDetail>()
                          .Include(x => x.Reimbursement).ThenInclude(r => r.Employee)
                          .Include(x => x.Patient)
                          .Include(x => x.CostCode)
                          .Select(x => new ReimbursementDetailResource
                          {
                              Id = x.Id,
                              ReimbursementId = x.ReimbursementId,
                              ReimbursementNo = x.Reimbursement.ReimbursementNo,
                              InvoiceNumber = x.InvoiceNumber,
                              InvoiceDate = x.InvoiceDate,
                              PatientName = x.Patient != null ? x.Patient.Name : "-",
                              Amount = x.Amount,
                              CostCode = x.CostCode != null ? x.CostCode.Code : "-",
                              DiagnoseId = x.DiagnoseId,
                              ClinicDiagnose = x.ClinicDiagnose,
                              DiagnoseRemark = x.DiagnoseRemark,
                              DiagnoseStatus = x.DiagnoseStatus ?? "Pending",
                              DiagnoseReject = x.DiagnoseReject,
                              AttachmentName = x.AttachmentName,
                              AttachmentPath = x.AttachmentPath
                          });

            return DataSourceLoader.Load(query, loadOptions);
        }

        public object GetListByBarcode(string barcode)
        {
            var listDetails = db.GetQuery<ReimbursementDetail>()
                .Include(x => x.Reimbursement).ThenInclude(r => r.Employee)
                .Include(x => x.Patient)
                .Include(x => x.Diagnose)
                .Where(x => x.Reimbursement != null && x.Reimbursement.ReimbursementNo == barcode)
                .Select(x => new
                {
                    Id = x.Id,
                    ReimbursementId = x.ReimbursementId,
                    ReimbursementNo = x.Reimbursement.ReimbursementNo,
                    InvoiceDate = x.InvoiceDate,
                    PatientName = x.Patient != null ? x.Patient.Name : " ",
                    DiagnoseStatus = x.DiagnoseStatus ?? "Pending",
                    DiagnoseId = x.DiagnoseId,
                    DiagnoseName = x.Diagnose != null ? x.Diagnose.Name : " ",
                    ClinicDiagnose = x.ClinicDiagnose,
                    DiagnoseRemark = x.DiagnoseRemark,

                    AttachmentName = x.AttachmentName,
                    AttachmentPath = x.AttachmentPath,
                    DiagnoseReject = x.DiagnoseReject,
                    MedicalProviderId = x.MedicalProviderId,
                    Amount = x.Amount,

                    EmployeeCode = (x.Reimbursement.Employee != null && x.Reimbursement.Employee.EmployeeNo != null)
                        ? x.Reimbursement.Employee.EmployeeNo.ToString()
                        : " ",

                    EmployeeName = (x.Reimbursement.Employee != null && x.Reimbursement.Employee.EmployeeName != null)
                        ? x.Reimbursement.Employee.EmployeeName.ToString()
                        : " ",

                    Remark = x.Remark,
                    VerificationStatus = x.VerificationStatus ?? "Pending",
                    ApprovedAmount = x.ApprovedAmount,
                    RejectReason = x.RejectReason,
                    DiagnoseDate = x.DiagnoseDate,
                    VerificationDate = x.VerificationDate
                })
                .Distinct()
                .ToList();

            return listDetails;
        }

        public ProcessResultResource ApproveVerify(Guid id, decimal amount, Guid? medicalProviderId, string userId)
        {
            var result = new ProcessResultResource();
            try
            {
                var detail = db.GetQuery<ReimbursementDetail>().FirstOrDefault(x => x.Id == id);
                if (detail == null)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Detail Reimbursement not found");
                    return result;
                }

                if (string.Equals(detail.DiagnoseStatus, "Pending", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(detail.DiagnoseStatus))
                {
                    result.Status = "Failed";
                    result.Messages.Add("Diagnose not found");
                    return result;
                }

                detail.ApprovedAmount = amount;
                detail.MedicalProviderId = medicalProviderId;
                detail.VerificationStatus = "Approved";
                detail.VerificationBy = userId;
                detail.VerificationDate = DateTime.Now;

                db.Update(detail, userId);
                db.SaveChanges();

                result.Status = "Success";
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }

        public async Task<object> GetUnverifiedList(string userId)
        {
            var query = db.GetQuery<ReimbursementDetail>()
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.Reimbursement != null && !x.Reimbursement.IsDeleted)
                .Where(x => x.Reimbursement.ReceiptFileDate != null || x.ReceiptFileDate != null || x.Reimbursement.ReceiptFileStatus == "Received")
                .Where(x => x.VerificationStatus == "Pending" || string.IsNullOrEmpty(x.VerificationStatus));

            var userRole = dataRoleServices.GetUserDataRole(userId, "HR");
            if (userRole == null)
                return new { Status = "Success", Count = 0, DiagnoseCount = 0, VerifyCount = 0, RejectCount = 0, DiagnoseList = new List<object>(), VerifyList = new List<object>(), RejectList = new List<object>(), Data = new List<object>() };

            var allowedDeptIds = dataRoleServices.GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = dataRoleServices.GetAllowedEmployeeIds(userId);
            var myEmployeeId = dataRoleServices.GetEmployeeIdByUserIds(userId);

            if (userRole.RoleType != "admin")
            {
                if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
                {
                    query = query.Where(x => (x.Reimbursement.Employee != null && x.Reimbursement.Employee.DepartmentId.HasValue && allowedDeptIds.Contains(x.Reimbursement.Employee.DepartmentId.Value))
                                          || (x.Reimbursement.EmployeeId.HasValue && allowedEmployeeIds.Contains(x.Reimbursement.EmployeeId.Value))
                                          || (x.Reimbursement.EmployeeId.HasValue && myEmployeeId.Contains(x.Reimbursement.EmployeeId.Value)));
                }
                else
                {
                    query = query.Where(x => false);
                }
            }

            var rawList = await query.Select(x => new
            {
                ReimbursementId = x.Reimbursement.Id,
                ReimbursementNo = x.Reimbursement.ReimbursementNo,
                EmployeeName = x.Reimbursement.Employee != null ? x.Reimbursement.Employee.EmployeeName : "-",
                ReimbursementDate = x.Reimbursement.ReimbursementDate,
                DiagnoseStatus = x.DiagnoseStatus ?? "Pending",
                VerificationStatus = x.VerificationStatus ?? "Pending"
            }).ToListAsync();

            var grouped = rawList.GroupBy(x => x.ReimbursementNo).ToList();
            var diagnoseList = new List<object>();
            var verifyList = new List<object>();

            foreach (var group in grouped)
            {
                var first = group.First();
                bool hasPendingDiagnose = group.Any(d => string.IsNullOrEmpty(d.DiagnoseStatus)
                    || d.DiagnoseStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase)
                    || d.DiagnoseStatus.Equals("Diagnosed", StringComparison.OrdinalIgnoreCase));

                if (hasPendingDiagnose)
                {
                    diagnoseList.Add(new { Id = first.ReimbursementId, ReimbursementNo = first.ReimbursementNo, EmployeeName = first.EmployeeName, ReimbursementDate = first.ReimbursementDate, Type = "diagnose" });
                }
                else
                {
                    verifyList.Add(new { Id = first.ReimbursementId, ReimbursementNo = first.ReimbursementNo, EmployeeName = first.EmployeeName, ReimbursementDate = first.ReimbursementDate, Type = "verify" });
                }
            }

            // Notifikasi untuk HRD Reject klaim reimbursement: Query data reimbursement yang di-reject
            var rejectQuery = db.GetQuery<ReimbursementDetail>()
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.Reimbursement != null && !x.Reimbursement.IsDeleted)
                .Where(x => x.VerificationStatus == "Rejected" || x.DiagnoseStatus == "Rejected");

            if (userRole.RoleType != "admin")
            {
                if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
                {
                    rejectQuery = rejectQuery.Where(x => (x.Reimbursement.Employee != null && x.Reimbursement.Employee.DepartmentId.HasValue && allowedDeptIds.Contains(x.Reimbursement.Employee.DepartmentId.Value))
                                                      || (x.Reimbursement.EmployeeId.HasValue && allowedEmployeeIds.Contains(x.Reimbursement.EmployeeId.Value))
                                                      || (x.Reimbursement.EmployeeId.HasValue && myEmployeeId.Contains(x.Reimbursement.EmployeeId.Value)));
                }
                else
                {
                    rejectQuery = rejectQuery.Where(x => false);
                }
            }

            var rawRejectList = await rejectQuery.Select(x => new
            {
                ReimbursementId = x.Reimbursement.Id,
                ReimbursementNo = x.Reimbursement.ReimbursementNo,
                EmployeeName = x.Reimbursement.Employee != null ? x.Reimbursement.Employee.EmployeeName : "-",
                ReimbursementDate = x.Reimbursement.ReimbursementDate,
                RejectDate = x.VerificationStatus == "Rejected" ? x.VerificationDate : x.DiagnoseDate,
                RejectReason = x.VerificationStatus == "Rejected" ? x.RejectReason : x.DiagnoseReject,
                RejectBy = x.VerificationStatus == "Rejected" ? x.VerificationBy : x.DiagnoseBy
            })
            .OrderByDescending(x => x.RejectDate)
            .Take(50)
            .ToListAsync();

            var rejectGrouped = rawRejectList.GroupBy(x => x.ReimbursementNo).ToList();
            var rejectList = new List<object>();

            foreach (var group in rejectGrouped)
            {
                var first = group.First();
                var reasons = group
                    .Select(g => g.RejectReason)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Distinct()
                    .ToList();
                var reasonText = reasons.Any() ? string.Join("; ", reasons) : "Ditolak oleh HRD";

                rejectList.Add(new
                {
                    Id = first.ReimbursementId,
                    ReimbursementNo = first.ReimbursementNo,
                    EmployeeName = first.EmployeeName,
                    ReimbursementDate = first.ReimbursementDate,
                    RejectDate = first.RejectDate,
                    RejectReason = reasonText,
                    RejectBy = first.RejectBy,
                    Type = "reject"
                });
            }

            var allData = diagnoseList.Concat(verifyList).Concat(rejectList).ToList();

            return new
            {
                Data = allData,
                DiagnoseList = diagnoseList,
                VerifyList = verifyList,
                RejectList = rejectList,
                DiagnoseCount = diagnoseList.Count,
                VerifyCount = verifyList.Count,
                RejectCount = rejectList.Count,
                Count = allData.Count,
                Status = "Success"
            };
        }

        public object GetReceiptDataByBarcode(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return null;

            var cleanBarcode = barcode.Trim();
            var reimbursement = db.GetQuery<Reimbursement>()
                .Include(x => x.Employee).ThenInclude(e => e.Division)
                .Include(x => x.Employee).ThenInclude(e => e.Department)
                .FirstOrDefault(x => !x.IsDeleted && x.ReimbursementNo == cleanBarcode);

            if (reimbursement == null)
                return null;

            var details = db.GetQuery<ReimbursementDetail>()
                .Include(x => x.Patient)
                .Include(x => x.Diagnose)
                .Where(x => !x.IsDeleted && x.ReimbursementId == reimbursement.Id)
                .Select(x => new
                {
                    Id = x.Id,
                    ReimbursementId = reimbursement.Id,
                    ReimbursementNo = reimbursement.ReimbursementNo,
                    EmployeeCode = (reimbursement.Employee != null && reimbursement.Employee.EmployeeNo != null)
                        ? reimbursement.Employee.EmployeeNo.ToString()
                        : "-",
                    EmployeeName = (reimbursement.Employee != null && reimbursement.Employee.EmployeeName != null)
                        ? reimbursement.Employee.EmployeeName
                        : "-",
                    InvoiceNumber = x.InvoiceNumber,
                    InvoiceDate = x.InvoiceDate,
                    PatientName = x.Patient != null
                        ? x.Patient.Name
                        : (reimbursement.Employee != null ? reimbursement.Employee.EmployeeName : "-"),
                    DiagnoseName = x.Diagnose != null ? x.Diagnose.Name : " ",
                    ClinicDiagnose = x.ClinicDiagnose,
                    DiagnoseStatus = x.DiagnoseStatus ?? "Pending",
                    VerificationStatus = x.VerificationStatus ?? "Pending",
                    Amount = x.Amount,
                    ApprovedAmount = x.ApprovedAmount,
                    AttachmentName = x.AttachmentName,
                    AttachmentPath = x.AttachmentPath,
                    Remark = x.Remark,
                    ReceiptFileDate = x.ReceiptFileDate ?? reimbursement.ReceiptFileDate,
                    ReceiptFileStatus = reimbursement.ReceiptFileStatus ?? "Pending"
                })
                .ToList();

            return new
            {
                Id = reimbursement.Id,
                ReimbursementNo = reimbursement.ReimbursementNo,
                ReimbursementDate = reimbursement.ReimbursementDate,
                EmployeeCode = reimbursement.Employee != null ? reimbursement.Employee.EmployeeNo : " ",
                EmployeeName = reimbursement.Employee != null ? reimbursement.Employee.EmployeeName : " ",
                Division = reimbursement.Employee != null && reimbursement.Employee.Division != null ? reimbursement.Employee.Division.Name : " ",
                Department = reimbursement.Employee != null && reimbursement.Employee.Department != null ? reimbursement.Employee.Department.Name : " ",
                Amount = reimbursement.Amount,
                ApprovedAmount = reimbursement.ApprovedAmount,
                DocStatus = reimbursement.DocStatus,
                ReceiptFileDate = reimbursement.ReceiptFileDate,
                ReceiptFileDateFormatted = reimbursement.ReceiptFileDate.HasValue ? reimbursement.ReceiptFileDate.Value.ToString("yyyy-MM-dd HH:mm:ss") : " ",
                ReceiptFileBy = reimbursement.ReceiptFileBy,
                ReceiptFileStatus = reimbursement.ReceiptFileStatus ?? "Pending",
                PrintUrl = "/MedicalReimbursement/ReimbursementRequest/Print?id=" + reimbursement.Id,
                Details = details
            };
        }

        public ProcessResultResource VerifyReceipt(Guid id, string userId)
        {
            var result = new ProcessResultResource();
            using var transaction = db.Database.BeginTransaction();
            try
            {
                var reimbursement = db.Reimbursement.Find(id);
                if (reimbursement == null)
                    throw new Exception("Reimbursement data not found.");

                var now = DateTime.Now;
                reimbursement.ReceiptFileDate = now;
                reimbursement.ReceiptFileBy = userId;
                reimbursement.ReceiptFileStatus = "Received";
                db.Update(reimbursement, userId);

                var details = db.GetQuery<ReimbursementDetail>()
                    .Where(d => d.ReimbursementId == id && !d.IsDeleted)
                    .ToList();

                foreach (var detail in details)
                {
                    detail.ReceiptFileDate = now;
                    detail.ReceiptFileBy = userId;
                    db.Update(detail, userId);
                }

                db.SaveChanges();
                transaction.Commit();

                result.Status = "Success";
                result.DocId = reimbursement.Id;
                result.Messages.Add($"Reimbursement file {reimbursement.ReimbursementNo} was successfully verified and received on {now:yyyy-MM-dd HH:mm:ss}.");
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }

        public object GetEmployeeLookup(DataSourceLoadOptions loadOptions, string userId, Guid? selectedEmployeeId = null)
        {
            var query = db.GetQuery<Employee>()
                .Include(x => x.Division)
                .Include(x => x.Department)
                .Where(x => !x.IsDeleted);

            var userRole = dataRoleServices.GetUserDataRole(userId, "Medical");
            var allowedDeptIds = dataRoleServices.GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = dataRoleServices.GetAllowedEmployeeIds(userId);

            if (allowedDeptIds.Any() || allowedEmployeeIds.Any())
            {
                query = query.Where(x => (x.DepartmentId.HasValue && allowedDeptIds.Contains(x.DepartmentId.Value))
                                      || allowedEmployeeIds.Contains(x.Id)
                                      || (selectedEmployeeId.HasValue && x.Id == selectedEmployeeId.Value));
            }
            else if (userRole.RoleType == "person")
            {
                var userEmployeeId = dataRoleServices.GetEmployeeIdByUserId(userId);
                query = query.Where(x => x.Id == userEmployeeId || (selectedEmployeeId.HasValue && x.Id == selectedEmployeeId.Value));
            }

            var result = query.Select(x => new
            {
                Id = x.Id,
                EmployeeNo = x.EmployeeNo,
                EmployeeName = x.EmployeeName,
                Division = x.Division != null ? x.Division.Name : " ",
                DepartmentName = x.Department != null ? x.Department.Name : " ",   
            });

            return DataSourceLoader.Load(result, loadOptions);
        }
    }
}