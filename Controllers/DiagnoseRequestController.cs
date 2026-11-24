using MedicalReimbursement.Services;
using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using System;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class DiagnoseRequestController : Controller
    {
        private readonly ReimbursementRequestService service;
        private readonly RoleService roleService;
        private const string _schema = "HR";

        public DiagnoseRequestController(ReimbursementRequestService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
        }

        public IActionResult Index()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            return View();
        }

        [HttpGet]
        public IActionResult GetPendingList(DataSourceLoadOptions loadOptions)
        {
            var data = service.GetPendingDiagnoseList(loadOptions);
            return Ok(data);
        }

 
        [HttpPost]
        public IActionResult ApproveDiagnose(Guid? id, Guid? diagnoseId)
        {
            try
            {
                var isAuthorized = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Approve", this.GetUserName(), _schema);
                if (!isAuthorized) return BadRequest("Unauthorized");

                var result = service.ApproveDiagnose(id, diagnoseId, this.GetUserDesc());
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        public IActionResult RejectDiagnose(Guid? id, string reason)
        {
            try
            {
                var isAuthorized = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Reject", this.GetUserName(), _schema);
                if (!isAuthorized) return BadRequest("Unauthorized");

                var result = service.RejectDiagnose(id, reason, this.GetUserDesc());
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpGet]
        public IActionResult GetListByBarcode(string barcode)
        {
            var data = service.GetListByBarcode(barcode);
            return Ok(data);
        }
    }
}
