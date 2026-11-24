using MedicalReimbursement.Services;
using DevExpress.XtraPrinting;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Views.ReimbursementRequest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MedicalReimbursement.Filters;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;

namespace MedicalReimbursement.Controllers
{
    [Area("MedicalReimbursement")]
    [Authorize]
    public class ReimbursementRequestController : Controller
    {
        private readonly ReimbursementRequestService service;
        private readonly RoleService roleService;
        //private readonly IActivityLogger activityLogger;
        private const string _schema = "HR";
        private const string _cachePrefix = "HR";

        public ReimbursementRequestController(ReimbursementRequestService service, RoleService roleService)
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
        public IActionResult Create()
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);

            var model = new ReimbursementResource();
            model.ReimbursementDate = DateTime.Today;
            model.ApprovalStatus = 0;
            model.DocStatus = "Draft";
            ViewBag.EditMode = "Create";
            service.ClearCahce(_cachePrefix, this.GetSessionId(), 60);

            return View("Edit", model);
        }

        [HttpGet]
        public IActionResult CreateEdit(Guid? id)
        {
            if (id.IsGuidEmpty())
            {
                return RedirectToAction(nameof(Create));
            }

            return RedirectToAction(nameof(Update), new { id });
        }

        [HttpGet]
        public IActionResult Update(Guid id)
        {
            roleService.AuthorizeMenu(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, this.GetUserName(), _schema);

            var model = new ReimbursementResource();

            model = service.Get(id);

            service.ClearCahce(_cachePrefix, this.GetSessionId(), 60);
            service.SetCache(id, _cachePrefix, this.GetSessionId(), 60);

            ViewBag.EditMode="Update";
            return View("Edit", model);
        }

        [HttpGet]
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            string userId = this.GetUserId()?.ToString();

            var result = service.GetList(loadOptions, userId);
            return Ok(result);
        }

        [HttpGet]
        public object GetEmployeeLookup(DataSourceLoadOptions loadOptions)
        {

            string userId = this.GetUserId()?.ToString();

            var result = service.GetEmployeeLookup(loadOptions, userId);
            return Ok(result);
        }

        [HttpGet]
        public IActionResult Get(Guid Id)
        {
            var data = service.Get(Id);
            return Ok(data);
        }
        [HttpGet]
        public object GetDetailRequest()
        {
            var data = service.GetDetailRequest(_cachePrefix, this.GetSessionId());
            return Ok(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddDetail([FromForm] ReimbursementDetailResource _res)
        {
            try
            {
                List<IFormFile> files = Request.Form.Files.ToList();
                var result = service.AddDetail(_res, files, _cachePrefix, this.GetSessionId());
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateDetail([FromForm] ReimbursementDetailResource _res)
        {
            try
            {
                List<IFormFile> files = Request.Form.Files.ToList();
                var result = service.UpdateDetail(_res, files, _cachePrefix, this.GetSessionId());
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        public IActionResult DeleteDetail(Guid? id)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Delete", this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var result2 = service.DeleteDetail(id, _cachePrefix, this.GetSessionId());
                return Ok(result2);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ReimbursementResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var result2 = service.Create(_res, this.GetUserDesc(), _cachePrefix, this.GetSessionId());
                return Ok(result2);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmDetail(Guid? detailId, decimal ApprovedAmount)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, "Confirm", this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var res = service.ConfirmDetail(detailId, ApprovedAmount, this.GetUserDesc());
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(ReimbursementResource _res)
        {
            try
            {
                var result = roleService.AuthorizeAction(this.GetUserId(), ControllerContext.ActionDescriptor.ControllerName, ControllerContext.ActionDescriptor.ActionName, this.GetUserName(), _schema);
                if (!result)
                    return BadRequest("Unauthorized");

                var result2 = service.Update(_res, this.GetUserDesc(), _cachePrefix, this.GetSessionId());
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
                    return BadRequest("Unauthorized");

                var result2 = service.Delete(id, this.GetUserDesc());
                return Ok(result2);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        [HttpGet]
        public IActionResult GetAttachment(Guid? reimbursementId)
        {
            var data = service.GetAttachment(reimbursementId);
            return Ok(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [DisableRequestSizeLimit]
        public IActionResult UploadAttachment(Guid? reimbursementId)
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

                if (reimbursementId.IsGuidEmpty())
                {
                    result.Status = "Failed";
                    result.Messages.Add("Reimbursement id cannot be empty.");
                    return Ok(result);
                }

                if (Request.Form.Files == null || Request.Form.Files.Count == 0)
                {
                    result.Status = "Failed";
                    result.Messages.Add("No file selected.");
                    return Ok(result);
                }

                if (Request.Form.Files.Count > 1)
                {
                    result.Status = "Failed";
                    result.Messages.Add("Only one attachment is allowed.");
                    return Ok(result);
                }

                var file = Request.Form.Files[0];

                var rootPath = Path.Combine(Directory.GetCurrentDirectory(), "Upload", "MedicalReimbursement");
                var generatedName = Guid.NewGuid().ToString("N");
                var savedName = this.UploadFile(file, rootPath, reimbursementId.Value.ToString(), generatedName);

                if (savedName.StartsWith("Error:", StringComparison.OrdinalIgnoreCase))
                {
                    result.Status = "Failed";
                    result.Messages.Add(savedName);
                    return Ok(result);
                }

                var relativePath = Path.Combine(reimbursementId.Value.ToString(), savedName).Replace("\\", "/");

                var uploadResult = service.UploadSingleAttachment(
                    reimbursementId,
                    Path.GetFileName(file.FileName),
                    relativePath,
                    file.Length,
                    this.GetUserDesc());

                return Ok(uploadResult);
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                return Ok(result);
            }
        }

        [HttpGet]
        public IActionResult ViewAttachment(Guid? reimbursementId)
        {
            try
            {
                var attachment = service.GetAttachmentEntity(reimbursementId);
                if (attachment == null)
                {
                    return NotFound("Attachment not found.");
                }

                var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "Upload", "MedicalReimbursement");
                var normalizedRelativePath = (attachment.FilePath ?? string.Empty).Replace("/", Path.DirectorySeparatorChar.ToString());
                var fullPath = Path.GetFullPath(Path.Combine(uploadRoot, normalizedRelativePath));
                var fullRoot = Path.GetFullPath(uploadRoot);

                if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Invalid attachment path.");
                }

                if (!System.IO.File.Exists(fullPath))
                {
                    return NotFound("Attachment file not found on server.");
                }

                Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
                Response.Headers["Pragma"] = "no-cache";
                Response.Headers["Expires"] = "0";
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{attachment.FileName}\"";
                return PhysicalFile(fullPath, "application/pdf");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }

        public IActionResult Print(Guid id)
        {
            var data = service.GetPrint(id);

            DevExpress.XtraReports.UI.XtraReport rpt = new RptMedicalReimbursement();
            rpt.DataSource = data;
            rpt.CreateDocument();

            PdfExportOptions pdfOptions = rpt.ExportOptions.Pdf;
            pdfOptions.DocumentOptions.Title = "Medical Reimbursement";

            using (MemoryStream ms = new MemoryStream())
            {
                rpt.ExportToPdf(ms, pdfOptions);
                return File(ms.ToArray(), "application/pdf");
            }
        }

        [HttpGet]
        public IActionResult ViewDetailAttachment(string path, string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    return NotFound("Attachment path is empty.");
                }


                var uploadRoot = Path.Combine(Directory.GetCurrentDirectory(), "Upload", "MedicalReimbursement");

                var normalizedPath = path.Replace("/", Path.DirectorySeparatorChar.ToString())
                                         .Replace("\\", Path.DirectorySeparatorChar.ToString())
                                         .TrimStart(Path.DirectorySeparatorChar);

                var fullPath = Path.GetFullPath(Path.Combine(uploadRoot, normalizedPath));
                var fullRoot = Path.GetFullPath(uploadRoot);

                if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest("Invalid attachment path.");
                }

                if (!System.IO.File.Exists(fullPath))
                {
                    return NotFound($"File not found on server at path: {fullPath}");
                }

                var extension = Path.GetExtension(fullPath).ToLowerInvariant();
                var contentType = extension switch
                {
                    ".pdf" => "application/pdf",
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    _ => "application/octet-stream"
                };

                var fileBytes = System.IO.File.ReadAllBytes(fullPath);

                Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName ?? Path.GetFileName(fullPath)}\"";

                return File(fileBytes, contentType);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.GetBaseException().Message);
            }
        }


        [HttpPost]
        [DisableRequestSizeLimit]
        public IActionResult SubmitUploadReimbursementRequest()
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

                string clinicType = Request.Form["clinicType"].ToString();
                if (string.IsNullOrEmpty(clinicType))
                {
                    result.Status = "Failed";
                    result.Messages.Add("Silakan pilih format klinik terlebih dahulu.");
                    return Ok(result);
                }

                var file = Request.Form.Files[0];
                var filePath = this.UploadFile(file);
                var uploadResult = service.UploadReimbursementReq(filePath, clinicType, this.GetUserDesc());

                return Ok(uploadResult);
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                return Ok(result);
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetUnverifiedList()
        {
            try
            {

                string userId = this.GetUserId()?.ToString();

                if (string.IsNullOrEmpty(userId))
                {
                    return Ok(new { Status = "Error", Count = 0, Message = "User tidak ditemukan" });
                }

                var result = await service.GetUnverifiedList(userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Status = "Error", Message = ex.GetBaseException().Message });
            }
        }
    }
}
