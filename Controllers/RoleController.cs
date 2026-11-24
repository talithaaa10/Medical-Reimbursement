
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NPOI.OpenXml4Net.OPC.Internal;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class RoleController : Controller
    {
        private readonly RoleService service;
        //private readonly IActivityLogger activityLogger;
        private const string _schema= "Admin";
        public RoleController(RoleService service)
        {
            this.service = service;
           // this.activityLogger = activityLogger;
        }
        public IActionResult Index()
        {
            service.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName,this.GetUserName(),_schema);
            //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
            return View();
        }
        [HttpGet]
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var result = service.GetList(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public object LookupRole(DataSourceLoadOptions loadOptions)
        {
            var result = service.LookupRole(loadOptions);
            return Ok(result);
        }
        [HttpGet]
        public object GetRoleDetail(DataSourceLoadOptions loadOptions, Guid RoleId)
        {
            var result = service.GetRoleDetail(loadOptions, RoleId);
            return Ok(result);
        }

        [HttpGet]
        public IActionResult GetForEdit(Guid Id)
        {
            var data = service.Get(Id);
            return Ok(data);
        }
        [HttpPost]
        //[Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Create(RoleResource _res)
        {
            try
            {
                var result = service.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName,this.GetUserName(),_schema);
                if (!result)
                {                    
                    return BadRequest(ErrorMessage.ErrUnauthorized);
                }
                service.Create(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok();
                //return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }
        [HttpPost]
        //[Authorize]
        [ValidateAntiForgeryToken]
        public IActionResult Update(RoleResource _res)
        {
            try
            {
                var result = service.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName,this.GetUserName(),_schema);
                if (!result)
                {                    
                    return BadRequest(ErrorMessage.ErrUnauthorized);
                }
                    
                service.Update(_res, this.GetUserDesc());
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                return Ok();
                //return RedirectToAction("Index");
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
                var result = service.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName,this.GetUserName(),_schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);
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

        [HttpPut]
        public IActionResult UpdateAuthorization(Guid key, string values)
        {
            try
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), "Success", "Success");
                service.UpdateRoleDetail(key, values, this.GetUserDesc());
                return Ok();
            }
            catch (Exception ex)
            {
                //activityLogger.Log(ControllerContext.ActionDescriptor.ActionName, _schema, ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), ex.GetBaseException().Message, "Failed");
                return BadRequest(ex.GetBaseException().Message);
            }
        }

    }
}
