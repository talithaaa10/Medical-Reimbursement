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
    public class GradeController : Controller
    {
        private readonly GradeService service;
        private readonly RoleService roleService;
        private const string _schema = "HR";

        public GradeController(GradeService service, RoleService roleService)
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
        public object GetList(DataSourceLoadOptions loadOptions,bool _selectBox=false)
        {
            var result = service.GetList(loadOptions, _selectBox);
            return Ok(result);
        }
        [HttpGet]
        public object GetClasification()
        {
            var result = service.GetClasification();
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
        public IActionResult Create(GradeResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2 = service.Create(_res, this.GetUserDesc());
                return Ok(result2);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(GradeResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2 = service.Update(_res, this.GetUserDesc());
                return Ok(result2);
            }
            catch (Exception ex)
            {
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
                    return BadRequest(ErrorMessage.ErrUnauthorized);

                var result2 = service.Delete(id, this.GetUserDesc());
                return Ok(result2);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }
    }
}
