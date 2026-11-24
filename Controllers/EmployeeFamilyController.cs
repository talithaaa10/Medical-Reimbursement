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
    public class EmployeeFamilyController : Controller
    {
        private readonly EmployeeFamilyService service;
        private readonly RoleService roleService;
        //private readonly IActivityLogger activityLogger;
        private const string _schema = "HR";

        public EmployeeFamilyController(EmployeeFamilyService service, RoleService roleService)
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
        public object GetLookupMR(DataSourceLoadOptions loadOptions,Guid? employeeId)
        {
            var result = service.GetLookupMR(loadOptions, employeeId);
            return Ok(result);
        }
       
    }
}
