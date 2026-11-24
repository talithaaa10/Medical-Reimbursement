using MedicalReimbursement.Services;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using System;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Route("MedicalReimbursement/[controller]")]
    [Route("MedicalReimbursement/ReimbursementRecap")]
    [Route("Administration/[controller]")]
    [Route("Administration/ReimbursementRecap")]
    public class RecapReimbursementController : Controller
    {
        private readonly ReimbursementRecapService service;
        private readonly RoleService roleService;
        private const string _schema = "HR";

        public RecapReimbursementController(ReimbursementRecapService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
        }

        // GET: /MedicalReimbursement/RecapReimbursement
        [HttpGet]
        [Route("")]
        [Route("Index")]
        public IActionResult Index()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            return View();
        }

        // Mengambil data recap akumulasi per karyawan untuk DevExtreme DataGrid
        [HttpGet]
        [Route("GetReportData")]
        public IActionResult GetReportData(string startDate, string endDate, DataSourceLoadOptions loadOptions)
        {
            try
            {
                var data = service.GetReportData(startDate, endDate);
                return Json(DataSourceLoader.Load(data, loadOptions));
            }
            catch (Exception ex)
            {
                return BadRequest("Gagal memuat data rekap: " + ex.GetBaseException().Message);
            }
        }

        [HttpGet]
        [Route("DownloadExcelReport")]
        public IActionResult DownloadExcelReport(string startDate, string endDate)
        {
            try
            {
                byte[] fileBytes = service.GenerateExcelReport(startDate, endDate);
                var fileName = $"Reimbursement_Recap_{startDate}_to_{endDate}.xlsx";
                return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (Exception ex)
            {
                return BadRequest("Gagal mengunduh berkas rekap: " + ex.GetBaseException().Message);
            }
        }
    }
}