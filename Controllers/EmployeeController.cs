using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly EmployeeService service;
        private readonly RoleService roleService;
        //private readonly IActivityLogger activityLogger;
        private const string _schema = "HR";

        public EmployeeController(EmployeeService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
            //this.activityLogger = activityLogger;
        }

        public IActionResult Index()
        {
            //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            return View();
        }

        [HttpGet]
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            string userId = this.GetUserId()?.ToString();
            var result = service.GetList(loadOptions, userId);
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
        public IActionResult GetEmployeeDetails(string employeeNumber)
        {
            var result = service.GetEmployeeDetails(employeeNumber);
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
        public IActionResult Update(EmployeeResource _res)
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

        [HttpGet]
        public IActionResult DownloadTemplate()
        {
            try
            {
                var content = service.DownloadTemplate();
                return File(content, MimeTypeMap.GetMimeType(".xlsx"), "Employee_Yearly_Budget_Template.xlsx");
            }
            catch (Exception ex)
            {
                //activityLogger.Log("DownloadTemplate", _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [DisableRequestSizeLimit]
        public IActionResult SubmitUploadYearlyBudget()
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

                var uploadResult = service.UploadYearlyBudget(filePath, this.GetUserDesc());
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
    }
}
