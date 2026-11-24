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
    public class MedicalProviderController : Controller
    {
        private readonly MedicalProviderService service;
        private readonly RoleService roleService;
        //private readonly IActivityLogger activityLogger;
        private const string _schema = "HR";

        public MedicalProviderController(MedicalProviderService service,RoleService roleService)
        {
            this.service = service;
            this.roleService = roleService;
           // this.activityLogger = activityLogger;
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
        //[Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Create(MedicalProviderResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2=service.Create(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok(result2);                
            }
            catch (Exception ex)
            {
               // activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }
        [HttpPost]
        //[Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Update(MedicalProviderResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2=service.Update(_res, this.GetUserDesc());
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
        //[Authorize]
        public IActionResult Delete(Guid? id)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2= service.Delete(id, this.GetUserDesc());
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
        [DisableRequestSizeLimit]
        public IActionResult SubmitUploadMedicalProvider()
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

                var uploadResult = service.UploadMedicalProvider(filePath, this.GetUserDesc());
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
