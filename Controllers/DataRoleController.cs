using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Resources;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Route("MedicalReimbursement/[controller]")]
    public class DataRoleController : Controller
    {
        private readonly DataRoleService _dataRoleService;

        public DataRoleController(DataRoleService dataRoleService)
        {
            _dataRoleService = dataRoleService;
        }

        [HttpGet]
        [Route("Index")]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [Route("GetList")]
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = _dataRoleService.GetList();
            return DataSourceLoader.Load(data, loadOptions);
        }

        [HttpGet]
        [Route("GetUserLookup")]
        public object GetUserLookup(DataSourceLoadOptions loadOptions)
        {
            return _dataRoleService.GetUserLookup(loadOptions);
        }

        [HttpGet]
        [Route("GetFormData")]
        public IActionResult GetFormData(Guid? id, Guid? userId)
        {
            var data = _dataRoleService.GetFormData(id, userId);
            return Ok(data);
        }


        [HttpGet]
        [Route("GetPageData")]
        public IActionResult GetPageData(Guid? userId)
        {
            var data = _dataRoleService.GetFormData(null, userId);
            return Ok(data);
        }


        [HttpPost]
        [Route("GetPersonsByDepartments")]
        public IActionResult GetPersonsByDepartments([FromBody] GetPersonsRequestPayload payload)
        {
            if (payload == null)
            {
                return Json(new List<PersonItemResource>());
            }

            var persons = _dataRoleService.GetPersonsByDepartments(payload.UserId, payload.DepartmentIds);
            return Json(persons);
        }

        // Endpoint Simpan (Create / Update DataRole)
        [HttpPost]
        [Route("Save")]
        public IActionResult Save([FromBody] SaveDataRoleRequestResource request)
        {
            if (request == null || request.UserId == Guid.Empty)
            {
                return BadRequest("Silakan pilih User terlebih dahulu.");
            }

            try
            {
                _dataRoleService.SaveSettings(request);
                return Ok(new { success = true, message = "Konfigurasi Data Role berhasil disimpan!" });
            }
            catch (Exception ex)
            {
                return BadRequest("Terjadi kesalahan: " + ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [Route("Delete")]
        public IActionResult Delete(Guid id)
        {
            try
            {
                _dataRoleService.Delete(id);
                return Ok(new { success = true, message = "Data Role berhasil dihapus." });
            }
            catch (Exception ex)
            {
                return BadRequest("Terjadi kesalahan: " + ex.GetBaseException().Message);
            }
        }
    }

    public class GetPersonsRequestPayload
    {
        public Guid UserId { get; set; }
        public List<Guid> DepartmentIds { get; set; } = new List<Guid>();
    }
}