using MedicalReimbursement.Services;
using DevExtreme.AspNet.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;

namespace MedicalReimbursement.Controllers

{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class ExpatriatController : Controller
    {
        private readonly ExpatriatService service;
        private readonly RoleService roleService;
        private const string _schema = "HR";

        public ExpatriatController(ExpatriatService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
            //this.activityLogger = activityLogger;
        }
        public IActionResult Index()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            return View();
        }

        [HttpGet]
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetList(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetLookup(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public object GetLookup2(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetLookup2(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public object GetLookupEmp(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetListByCode(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public IActionResult GetExpatriatDetails(string employeeNumber)
        {
            var result = service.GetExpatriatDetails(employeeNumber);
            return Ok(result);
        }

        [HttpGet]
        public IActionResult Get(Guid Id)
        {
            var data = service.Get(Id);
            return Ok(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(ExpatriatResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                {
                    var errorResult = new ProcessResultResource();
                    errorResult.Status = "Failed";
                    errorResult.Messages.Add("Unauthorized");
                    return Ok(errorResult);
                }

                var result2 = service.Update(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok(result2);
            }
            catch (Exception ex)
            {
                var result = new ProcessResultResource();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return Ok(result);
            }
        }
        [HttpPost]
        [DisableRequestSizeLimit]
        public IActionResult SubmitUploadExpatriat()
        {
            var result = new ProcessResultResource();
            try
            {
                var authResult = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Update", this.GetUserName(), _schema);
                if (!authResult)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Unauthorized");
                    return Ok(result);
                }

                if (Request.Form.Files == null || Request.Form.Files.Count == 0)
                {
                    result.Status = "Failed";
                    result.Messages.Add("No files selected to upload");
                    return Ok(result);
                }

                var file = Request.Form.Files[0];
                var filePath = this.UploadFile(file);

                var uploadResult = service.UploadExpatriat(filePath, this.GetUserDesc());
                //activityLogger.Log("SubmitUploadYearlyBudget", _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), uploadResult.Status, uploadResult.Status);

                return Ok(uploadResult);
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                //activityLogger.Log("SubmitUploadYearlyBudget", _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return Ok(result);
            }
        }
        [HttpGet]
        public IActionResult DownloadTemplate()
        {
            try
            {
                var content = service.DownloadTemplate();
                return File(content, MimeTypeMap.GetMimeType(".xlsx"), "Employee_Expatriat.xlsx");
            }
            catch (Exception ex)
            {
                //activityLogger.Log("DownloadTemplate", _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }
        [HttpPost]
        public IActionResult Delete(Guid? id)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                service.Delete(id, this.GetUserDesc());
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

    }
}
