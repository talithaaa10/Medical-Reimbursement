using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using NPOI.OpenXml4Net.OPC.Internal;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class UserController : Controller
    {
        private readonly UserService service;
       // private readonly IActivityLogger activityLogger;
        private readonly RoleService roleService;
        private const string _schema = "Admin";
        public UserController(UserService service,RoleService roleService)
        {
            this.service = service;
            //this.activityLogger = activityLogger;
            this.roleService = roleService;
        }
        public IActionResult Index()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
            //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
            return View();
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetList(loadOptions);
            return Ok(result);
        }
        //public object GetUserPlant(DataSourceLoadOptions loadOptions, Guid UserId)
        //{
        //    var result = service.GetUserPlantList(loadOptions, UserId);
        //    return Ok(result);
        //}
        //public object GetUserApproval(DataSourceLoadOptions loadOptions, Guid UserId)
        //{
        //    var result = service.GetUserApprovalList(loadOptions, UserId);
        //    return Ok(result);
        //}

        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetLookup(loadOptions);
            return Ok(result);
        }
        public object GetLookup2(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetLookup2(loadOptions);
            return Ok(result);
        }


        [HttpGet]
        public IActionResult GetForEdit(Guid Id)
        {
            var data = service.Get(Id);
            return Ok(data);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(UserResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                service.Create(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok();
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
        public IActionResult Update(UserResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                service.Update(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok();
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
                service.Delete(id, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");

                return NoContent();
            }
            catch (Exception ex)
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        //[HttpPost]
        //public IActionResult CreateUserPlant(string values)
        //{
        //    try
        //    {

        //        //var result = RoleHelper.AuthorizeAction(this.User, ControllerContext.ActionDescriptor.ControllerName, "Create");
        //        //if (!result)
        //        //    return BadRequest("You do not have the necessary permissions to perform this action. Please contact your administrator for assistance.");

        //        var _userPlant = new UserPlantResource();
        //        JsonConvert.PopulateObject(values, _userPlant);

        //        if (!TryValidateModel(_userPlant))
        //            return BadRequest(ModelState.GetFullErrorMessage());
        //        service.CreateUserPlant(_userPlant, this.GetUserDesc());
        //        return Ok();
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.GetBaseException().Message);
        //    }
        //}
        //[HttpPut]
        //public IActionResult UpdateUserPlant(Guid key, string values)
        //{
        //    try
        //    {
        //        var result = RoleHelper.AuthorizeAction(this.User, ControllerContext.ActionDescriptor.ControllerName, "Update");
        //        if (!result)
        //            return BadRequest(ErrorMessage.ErrUnauthorized);
        //        var _userPlant = service.GetUserPlant(key);
        //        JsonConvert.PopulateObject(values, _userPlant);

        //        if (!TryValidateModel(_userPlant))
        //            return BadRequest(ModelState.GetFullErrorMessage());

        //        service.UpdateUserPlant(_userPlant, this.GetUserName());

        //        return Ok();
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.GetBaseException().Message);
        //    }
        //}

        //[HttpDelete]
        //public IActionResult DeleteUserPlant(Guid key)
        //{
        //    try
        //    {
        //        var result = RoleHelper.AuthorizeAction(this.User, ControllerContext.ActionDescriptor.ControllerName, "Delete");
        //        if (!result)
        //            return BadRequest(ErrorMessage.ErrUnauthorized);
        //        service.DeleteUserPlant(key, this.GetUserDesc());

        //        return NoContent();
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.GetBaseException().Message);
        //    }

        //}

        public IActionResult Profile(string type)
        {
            var data = service.GetProfile(this.GetUserId());
            if (type == "expired")
                ViewBag.ErrorMessage = "Your password is expired. Please change your password";

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(ProfileResource res, string oldPassword, string newPassword, string confirmation)
        {
            try
            {
                service.UpdateProfile(this.GetUserDesc(), res, oldPassword, newPassword, confirmation);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = new HtmlString(ex.GetBaseException().Message);
                return View();
            }
        }

        [HttpPost]
        public IActionResult CreateUserApproval(string values)
        {
            try
            {
                var _userPlant = new UserApprovalResource();
                JsonConvert.PopulateObject(values, _userPlant);

                if (!TryValidateModel(_userPlant))
                    return BadRequest(ModelState.GetFullErrorMessage());
                service.CreateUserApproval(_userPlant, this.GetUserDesc());
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }
        [HttpPut]
        public IActionResult UpdateUserApproval(Guid key, string values)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);
                var _userPlant = service.GetUserApproval(key);
                JsonConvert.PopulateObject(values, _userPlant);

                if (!TryValidateModel(_userPlant))
                    return BadRequest(ModelState.GetFullErrorMessage());

                service.UpdateUserApproval(_userPlant, this.GetUserName());

                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpDelete]
        public IActionResult DeleteUserApproval(Guid key)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);
                roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);
                service.DeleteUserApproval(key, this.GetUserDesc());

                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }

        }

        [HttpGet]
        public object GetUserApproval(DataSourceLoadOptions loadOptions, Guid UserId)
        {
            var result = service.GetUserApproval(loadOptions, UserId, this.GetUserDesc());
            return Ok(result);
        }
        //[HttpPut]
        //public IActionResult UpdateUserApproval(Guid key, string values)
        //{
        //    try
        //    {
        //        service.UpdateUserApproval(key, values, this.GetUserDesc());
        //        return Ok();
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.GetBaseException().Message);
        //    }
        //}
        //[HttpGet]
        //public object GetUserWarehouse(DataSourceLoadOptions loadOptions, Guid UserId)
        //{
        //    var result = service.GetUserWarehouse(loadOptions, UserId, this.GetUserDesc());
        //    return Ok(result);
        //}
        //[HttpPut]
        //public IActionResult UpdateUserWarehouse(Guid key, string values)
        //{
        //    try
        //    {
        //        service.UpdateUserWarehouse(key, values, this.GetUserDesc());
        //        return Ok();
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(ex.GetBaseException().Message);
        //    }
        //}

        //[HttpPost]
        //[DisableRequestSizeLimit]
        //public IActionResult UploadSignature(Guid Id)
        //{
        //    var result2 = new ProcessResultResource();
        //    try
        //    {
        //        var result = RoleHelper.AuthorizeAction(User, ControllerContext.ActionDescriptor.ControllerName, "Update");

        //        if (Request.Form.Files == null || Request.Form.Files.Count == 0)
        //        {

        //            result2.Status = "Failed";
        //            result2.Messages.Add("No files selected to upload");

        //            return Ok(result2);
        //        }

        //        var file = Request.Form.Files[0];
        //        var filePath = this.Uploadignature(file);


        //        var result1 = service.UploadSignature(filePath, Id, this.GetUserDesc());

        //        return Ok(result1);
        //    }
        //    catch (Exception ex)
        //    {
        //        result2.Status = "Failed";
        //        result2.Messages.Add(ex.GetBaseException().Message);

        //        return Ok(result2);
        //    }
        //}
    }
}
