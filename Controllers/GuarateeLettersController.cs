using DevExpress.XtraPrinting;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Services;
using MedicalReimbursement.Views.GuaranteeLetter;
using MedicalReimbursement.Views.ReimbursementRequest;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Models;
using MedicalReimbursement.Resources;
using MedicalReimbursement.Helpers;
using System;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    public class GuaranteeLetterController : Controller
    {
        private readonly GuaranteeLetterService _service;

        public GuaranteeLetterController(GuaranteeLetterService service)
        {
            _service = service;
        }


        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult GetList(DataSourceLoadOptions loadOptions)
        {
            string userId = this.GetUserId()?.ToString();
            var data = _service.GetList(userId);
            return Json(DataSourceLoader.Load(data, loadOptions));
        }

        [HttpGet]
        public IActionResult Get(Guid id)
        {
            var data = _service.GetById(id);
            return Json(data);
        }

        [HttpGet]
        public IActionResult GetEmployees(DataSourceLoadOptions loadOptions)
        {
            string userId = this.GetUserId()?.ToString();
            var data = _service.GetEmployees(userId);
            return Json(DataSourceLoader.Load(data, loadOptions));
        }

        [HttpGet]
        public IActionResult GetPatientsByEmployee(Guid employeeId, DataSourceLoadOptions loadOptions)
        {
            var data = _service.GetPatientsByEmployee(employeeId);
            return Json(DataSourceLoader.Load(data, loadOptions));
        }

        [HttpGet]
        public IActionResult GetHospitals(DataSourceLoadOptions loadOptions)
        {
            var data = _service.GetHospitals();
            return Json(DataSourceLoader.Load(data, loadOptions));
        }

        [HttpPost]
        public IActionResult Create(GuaranteeLetterCreateResource model)
        {
            try
            {
                string currentUser = User.Identity?.Name ?? "System";
                _service.Create(model, currentUser);

                return Json(new { Status = "Success", Message = "Data saved with success" });
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult Update(GuaranteeLetterCreateResource model)
        {
            try
            {
                string currentUser = User.Identity?.Name ?? "System";
                _service.Update(model, currentUser);

                return Json(new { Status = "Success", Message = "Data updated with success" });
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult Delete(Guid id)
        {
            try
            {
                _service.Delete(id);
                return Json(new { Status = "Success", Message = "Data deleted with success" });
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Message = ex.Message });
            }
        }

        [HttpGet]
        public IActionResult PrintGL(Guid id)
        {
            var data = _service.GetPrintData(id);

            if (data == null)
            {
                return NotFound("Guarantee Letter data not found.");
            }

            DevExpress.XtraReports.UI.XtraReport rpt = new GuaranteeLetterReport();

            rpt.DataSource = new List<GuaranteeLetterPrintResource> { data };

            var objectDataSource = rpt.ComponentStorage
                .OfType<DevExpress.DataAccess.ObjectBinding.ObjectDataSource>()
                .FirstOrDefault(x => x.Name == "objectDataSource2");

            if (objectDataSource != null)
            {
                objectDataSource.DataSource = typeof(GuaranteeLetterPrintResource);
            }

            rpt.CreateDocument();

            PdfExportOptions pdfOptions = rpt.ExportOptions.Pdf;
            pdfOptions.DocumentOptions.Title = "Guarantee Letter Request";

            using (MemoryStream ms = new MemoryStream())
            {
                rpt.ExportToPdf(ms, pdfOptions);
                return File(ms.ToArray(), "application/pdf");
            }
        }

    }
}