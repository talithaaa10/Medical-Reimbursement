using MedicalReimbursement.Services;
using DevExtreme.AspNet.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class VerifyController : Controller
    {
            private readonly ReimbursementRequestService service;
            private readonly RoleService roleService;
            private const string _schema = "HR";

            public VerifyController(ReimbursementRequestService service, RoleService roleService)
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
            public IActionResult GetListByBarcode(string barcode)
            {
                try
                {
                    var data = service.GetListByBarcode(barcode);
                    return Json(data);
                }
                catch (Exception ex)
                {
                    return BadRequest(ex.GetBaseException().Message);
                }
            }

        [HttpGet]
        public IActionResult GetPendingList(DataSourceLoadOptions loadOptions)
        {
            var data = service.GetPendingDiagnoseList(loadOptions);
            return Ok(data);
        }


        [HttpPost]
        public IActionResult Approve(Guid id, decimal amount, Guid? medicalProviderId)
        {
            try
            {
                var isAuthorized = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Approve", this.GetUserName(), _schema);
                if (!isAuthorized) return BadRequest("Unauthorized");

                var userId = this.GetUserDesc();

                var result = service.ApproveVerify(id, amount, medicalProviderId, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        public IActionResult Reject(Guid id, string reason) 
        {
            try
            {
                var isAuthorized = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Reject", this.GetUserName(), _schema);
                if (!isAuthorized) return BadRequest("Unauthorized");

                var result = service.RejectVerification(id, reason, this.GetUserDesc());

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

    }
}
