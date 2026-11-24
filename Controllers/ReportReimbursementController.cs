using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Mvc;
using System;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Route("MedicalReimbursement/[controller]")]
    [Route("MedicalReimbursement/ReimbursementReport")]
    [Route("Administration/[controller]")]
    [Route("Administration/ReimbursementReport")]
    public class ReportReimbursementController : Controller
    {
        private readonly ReportReimbursementService service;
        private readonly RoleService roleService;

        public ReportReimbursementController(ReportReimbursementService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
        }

        [HttpGet]
        [Route("")]
        [Route("Index")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [Route("GetReportData")]
        public IActionResult GetReportData(string startDate, string endDate)
        {
            try
            {
                if (!DateTime.TryParse(startDate, out _) || !DateTime.TryParse(endDate, out _))
                {
                    return BadRequest("Format tanggal tidak valid. Gunakan format YYYY-MM-DD.");
                }


                var data = service.GetReportData(startDate, endDate);
                return Json(data);
            }
            catch (Exception ex)
            {
                return BadRequest("Gagal memuat data laporan: " + ex.GetBaseException().Message);
            }
        }

        [HttpGet]
        [Route("DownloadExcelReport")]
        public IActionResult DownloadExcelReport(string startDate, string endDate)
        {
            try
            {
                byte[] fileBytes = service.GenerateExcelReport(startDate, endDate);
                var fileName = $"Report_Reimbursement_{startDate}_to_{endDate}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest("Gagal mengunduh berkas laporan: " + ex.GetBaseException().Message);
            }
        }
    }
}