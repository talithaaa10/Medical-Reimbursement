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
    public class ReimbursementLimitController : Controller
    {
        private readonly ReimbursementLimitService service;
        private readonly RoleService roleService;
        //private readonly IActivityLogger activityLogger;
        private const string _schema = "HR";

        public ReimbursementLimitController(ReimbursementLimitService service, RoleService roleService)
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
            var result = service.GetList(loadOptions);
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
        public IActionResult Create(ReimbursementLimitResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var result2 = service.Create(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok(result2);
            }
            catch (Exception ex)
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(ReimbursementLimitResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var result2 = service.Update(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok(result2);
            }
            catch (Exception ex)
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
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
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return NoContent();
            }
            catch (Exception ex)
            {
               // activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }
    }
}
