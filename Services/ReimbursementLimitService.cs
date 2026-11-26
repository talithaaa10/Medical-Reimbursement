using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Services
{
    public class ReimbursementLimitService
    {
        private readonly DataContext db;

        private enum GlassesClaimType
        {
            None,
            Frame,
            Lens
        }

        public ReimbursementLimitService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<ReimbursementLimit>()
                         .Project().To<ReimbursementLimitResource>()
                         .ToList();

            EnrichGlassesAndBudgetInfoBatch(data);
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object Get(Guid Id)
        {
            var data = db.Get<ReimbursementLimit, ReimbursementLimitResource>(Id);

            if (data != null)
            {
                EnrichGlassesAndBudgetInfo(data);
            }

            return data;
        }

        private void ValidateResource(ReimbursementLimitResource res, ProcessResultResource result)
        {
            if (res.FiscalYear.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Fiscal Year cannot be empty.");
            }
            if (res.EmployeeCode.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Employee Code cannot be empty.");
            }
            if (res.RemainingLimit < 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Remaining Limit cannot be negative.");
            }
        }

        public ProcessResultResource Create(ReimbursementLimitResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = new ReimbursementLimit();
                    model.MapFrom(_res);
                    db.Create(model, userId);
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }

            return result;
        }

        public ProcessResultResource Update(ReimbursementLimitResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = db.ReimbursementLimit.Find(_res.Id);
                    if (model == null)
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Data not found.");
                        return result;
                    }

                    model.MapFrom(_res);
                    db.Update(model, userId);
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }

            return result;
        }

        public ProcessResultResource Delete(Guid? id, string userId)
        {
            var result = new ProcessResultResource();
            var transaction = db.Database.BeginTransaction();
            try
            {
                db.Delete<ReimbursementLimit>(id, userId);
                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }

        public ProcessResultResource ReimbursementLimit(ReimbursementLimitResource _res, string userId)
        {
            if (_res.Id == Guid.Empty)
                return Create(_res, userId);

            return Update(_res, userId);
        }

        private static GlassesClaimType GetGlassesClaimType(string code, string description)
        {
            var cleanCode = (code ?? string.Empty).Trim().ToUpperInvariant();

            if (cleanCode == "F") return GlassesClaimType.Frame;
            if (cleanCode == "G") return GlassesClaimType.Lens;

            return GlassesClaimType.None;
        }

        private void EnrichGlassesAndBudgetInfoBatch(List<ReimbursementLimitResource> items)
        {
            if (items == null || items.Count == 0) return;

            var employeeIds = items
                .Where(x => x.EmployeeId.HasValue && x.EmployeeId.Value != Guid.Empty)
                .Select(x => x.EmployeeId.Value)
                .Distinct()
                .ToList();

            if (employeeIds.Count == 0) return;

            var employeeBudgets = db.GetQuery<Employee>()
                .Where(e => employeeIds.Contains(e.Id))
                .Select(e => new { e.Id, e.YearlyBudget })
                .ToDictionary(e => e.Id, e => e.YearlyBudget);

            var glassesConfig = db.GetQuery<GlassesBenefitConfig>()
                .Where(x => x.IsActive)
                .Select(x => new { x.FrameLimit, x.LensLimit, x.FramePeriodYears, x.LensPeriodYears })
                .FirstOrDefault();

            decimal initialFrameBudget = glassesConfig?.FrameLimit ?? 0;
            decimal initialGlassBudget = glassesConfig?.LensLimit ?? 0;
            int frameYears = glassesConfig?.FramePeriodYears ?? 2;
            int lensYears = glassesConfig?.LensPeriodYears ?? 1;

            var allApprovedClaims = db.GetQuery<ReimbursementDetail>()
                .Where(x => x.Reimbursement.EmployeeId.HasValue
                         && employeeIds.Contains(x.Reimbursement.EmployeeId.Value)
                         && x.VerificationStatus == "Approved"
                         && x.CostCode != null)
                .Select(x => new
                {
                    EmployeeId = x.Reimbursement.EmployeeId.Value,
                    x.InvoiceDate,
                    Code = x.CostCode.Code ?? "",
                    Description = x.CostCode.Description ?? "",
                    Amount = x.ApprovedAmount ?? x.Amount
                })
                .ToList()
                .Select(x => new
                {
                    x.EmployeeId,
                    x.InvoiceDate,
                    Type = GetGlassesClaimType(x.Code, x.Description),
                    x.Amount
                })
                .Where(x => x.Type != GlassesClaimType.None)
                .GroupBy(x => x.EmployeeId)
                .ToDictionary(g => g.Key, g => g.ToList());

            DateTime activeFramePeriodStart = DateTime.Now.AddYears(-frameYears);
            DateTime activeLensPeriodStart = DateTime.Now.AddYears(-lensYears);

            foreach (var res in items)
            {
                if (!res.EmployeeId.HasValue || res.EmployeeId.Value == Guid.Empty) continue;
                var empId = res.EmployeeId.Value;

                res.YearlyBudget = employeeBudgets.TryGetValue(empId, out var yb) ? yb : 0;

                if (!allApprovedClaims.TryGetValue(empId, out var empClaims) || empClaims.Count == 0)
                {
                    res.LastFrameClaim = null;
                    res.FrameBudget = initialFrameBudget;
                    res.LastGlassClaim = null;
                    res.GlassBudget = initialGlassBudget;
                    continue;
                }

                var frameClaims = empClaims.Where(x => x.Type == GlassesClaimType.Frame)
                    .OrderByDescending(x => x.InvoiceDate)
                    .ToList();

                res.LastFrameClaim = frameClaims.Count > 0 ? (DateTime?)frameClaims[0].InvoiceDate : null;
                if (res.LastFrameClaim.HasValue && res.LastFrameClaim.Value > activeFramePeriodStart)
                {
                    var consumedFrame = frameClaims.Where(x => x.InvoiceDate > activeFramePeriodStart).Sum(x => x.Amount);
                    var remainingFrame = initialFrameBudget - consumedFrame;
                    res.FrameBudget = remainingFrame > 0 ? remainingFrame : 0;
                }
                else
                {
                    res.FrameBudget = initialFrameBudget;
                }

                var glassClaims = empClaims.Where(x => x.Type == GlassesClaimType.Lens)
                    .OrderByDescending(x => x.InvoiceDate)
                    .ToList();

                res.LastGlassClaim = glassClaims.Count > 0 ? (DateTime?)glassClaims[0].InvoiceDate : null;
                if (res.LastGlassClaim.HasValue && res.LastGlassClaim.Value > activeLensPeriodStart)
                {
                    var consumedGlass = glassClaims.Where(x => x.InvoiceDate > activeLensPeriodStart).Sum(x => x.Amount);
                    var remainingGlass = initialGlassBudget - consumedGlass;
                    res.GlassBudget = remainingGlass > 0 ? remainingGlass : 0;
                }
                else
                {
                    res.GlassBudget = initialGlassBudget;
                }
            }
        }

        private void EnrichGlassesAndBudgetInfo(ReimbursementLimitResource res)
        {
            if (res.EmployeeId == null || res.EmployeeId == Guid.Empty) return;

            var employee = db.Employee.Find(res.EmployeeId);
            res.YearlyBudget = employee?.YearlyBudget ?? 0;

            var glassesConfig = db.GetQuery<GlassesBenefitConfig>().FirstOrDefault(x => x.IsActive);
            decimal initialFrameBudget = glassesConfig?.FrameLimit ?? 0;
            decimal initialGlassBudget = glassesConfig?.LensLimit ?? 0;

            int frameYears = glassesConfig?.FramePeriodYears ?? 2;
            int lensYears = glassesConfig?.LensPeriodYears ?? 1;

            var approvedGlassesClaims = db.GetQuery<ReimbursementDetail>()
                .Where(x => x.Reimbursement.EmployeeId == res.EmployeeId && x.VerificationStatus == "Approved" && x.CostCode != null)
                .Select(x => new
                {
                    x.InvoiceDate,
                    Code = x.CostCode.Code ?? "",
                    Description = x.CostCode.Description ?? "",
                    Amount = x.ApprovedAmount ?? x.Amount
                })
                .ToList()
                .Select(x => new
                {
                    x.InvoiceDate,
                    Type = GetGlassesClaimType(x.Code, x.Description),
                    x.Amount
                })
                .Where(x => x.Type != GlassesClaimType.None)
                .ToList();

            var frameClaims = approvedGlassesClaims.Where(x => x.Type == GlassesClaimType.Frame)
                                                    .OrderByDescending(x => x.InvoiceDate)
                                                    .ToList();

            res.LastFrameClaim = frameClaims.Select(x => x.InvoiceDate).Cast<DateTime?>().FirstOrDefault();

            if (frameClaims.Any() && res.LastFrameClaim.HasValue)
            {
                DateTime activeFramePeriodStart = DateTime.Now.AddYears(-frameYears);

                if (res.LastFrameClaim.Value > activeFramePeriodStart)
                {
                    var consumedFrame = frameClaims.Where(x => x.InvoiceDate > activeFramePeriodStart).Sum(x => x.Amount);
                    var remainingFrame = initialFrameBudget - consumedFrame;
                    res.FrameBudget = remainingFrame > 0 ? remainingFrame : 0;
                }
                else
                {
                    res.FrameBudget = initialFrameBudget;
                }
            }
            else
            {
                res.FrameBudget = initialFrameBudget;
            }
            var glassClaims = approvedGlassesClaims.Where(x => x.Type == GlassesClaimType.Lens)
                                                    .OrderByDescending(x => x.InvoiceDate)
                                                    .ToList();

            res.LastGlassClaim = glassClaims.Select(x => x.InvoiceDate).Cast<DateTime?>().FirstOrDefault();

            if (glassClaims.Any() && res.LastGlassClaim.HasValue)
            {
                DateTime activeLensPeriodStart = DateTime.Now.AddYears(-lensYears);
                if (res.LastGlassClaim.Value > activeLensPeriodStart)
                {

                    var consumedGlass = glassClaims.Where(x => x.InvoiceDate > activeLensPeriodStart).Sum(x => x.Amount);
                    var remainingGlass = initialGlassBudget - consumedGlass;
                    res.GlassBudget = remainingGlass > 0 ? remainingGlass : 0;
                }
                else
                {
                    res.GlassBudget = initialGlassBudget;
                }
            }
            else
            {
                res.GlassBudget = initialGlassBudget;
            }
        }
    }
}