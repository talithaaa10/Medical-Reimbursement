using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Helpers;
using System;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Route("MedicalReimbursement/[controller]")]
    [Route("Administration/[controller]")]
    [Authorize]
    public class ReceiptFileController : Controller
    {
        private readonly ReimbursementRequestService service;
        private readonly RoleService roleService;
        private const string _schema = "HR";

        public ReceiptFileController(ReimbursementRequestService service, RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
        }

        [HttpGet]
        [Route("")]
        [Route("Index")]
        public IActionResult Index()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            return View();
        }

        [HttpGet]
        [Route("GetReceiptDataByBarcode")]
        public IActionResult GetReceiptDataByBarcode(string barcode)
        {
            try
            {
                var data = service.GetReceiptDataByBarcode(barcode);
                if (data == null)
                {
                    return NotFound(new { message = "Reimbursement data with the specified number/barcode was not found." });
                }
                return Ok(data);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [Route("VerifyReceipt")]
        public IActionResult VerifyReceipt(Guid id)
        {
            try
            {
                var isAuthorized = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Approve", this.GetUserName(), _schema);
                if (!isAuthorized) return BadRequest("Unauthorized");

                var userId = this.GetUserDesc();
                var result = service.VerifyReceipt(id, userId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }
    }
}
