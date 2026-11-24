using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Helpers
{
    public static class ControllerBaseExtensions
    {
        public static string GetHost(this ControllerBase controller)
        {
            var host = $"{controller.Request.Scheme}://{controller.Request.Host}{controller.Request.PathBase}";

            return host;
        }

        public static Guid? GetUserId(this ControllerBase controller)
        {
            return controller.User.Claims.FirstOrDefault(x => x.Type == "UserId")?.Value.ToGuid();
        }
        public static string GetUserName(this ControllerBase controller)
        {
            //return controller.User.Claims.FirstOrDefault(x => x.Type == "UserName")?.Value.ToString();
            var deserialized = controller.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized != null)
            {
                var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);
                return userRes?.UserName;
            }
            return "";
        }
        public static string GetSessionId(this ControllerBase controller)
        {
            return controller.User.Claims.FirstOrDefault(x => x.Type == "SessionId")?.Value.ToString();
        }
        public static string GetUserDesc(this ControllerBase controller)
        {            
            var deserialized = controller.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized != null) {
                var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);
                return userRes?.Name;
            }
            return "";
            
        }


        public static void AuthorizePrivilege(this ControllerBase controller, string module)
        {
            var deserialized = controller.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            if (userRes == null) throw new UnauthorizedException();
            if (userRes.IsAdministrator) return;
            if (userRes.Privileges.IsEmpty()) throw new UnauthorizedException();

            var listPrivilege = userRes.Privileges.Split(';');
            if (!listPrivilege.Any(x => x == module)) throw new UnauthorizedException();
        }
        public static bool AuthorizeFunction(this ControllerBase controller, string module)
        {
            var deserialized = controller.User.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            if (userRes == null) return false;
            if (userRes.IsAdministrator) return true;
            if (userRes.Privileges.IsEmpty()) return false;

            var listPrivilege = userRes.Privileges.Split(';');
            if (listPrivilege.Any(x => x == module))
                return true;
            else
                return false;
        }


        public static IActionResult Redirect(this ControllerBase controller, string returnUrl, IActionResult defaultRedirect)
        {
            if (returnUrl.IsNotEmpty() && controller.Url.IsLocalUrl(returnUrl))
                return controller.Redirect(returnUrl);

            return defaultRedirect;
        }

        public static string UploadFileImport(this ControllerBase controller, IFormFile file,  string path, string folder)
        {
            if (file.Length == 0) return null;
            
            string newPath = Path.Combine(path, folder);
            var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "___" + ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Trim('"');

            var fullPath = Path.Combine(newPath, fileName);
            
            
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fullPath;
        }

        public static string UploadFile(this ControllerBase controller, IFormFile file, string path)
        {
            if (file.Length == 0)
                return null;

            if (!Directory.Exists(path)) Directory.CreateDirectory(path);

            var fileName = ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Trim('"');

            var fullPath = Path.Combine(path, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fullPath;
        }

        public static string UploadFile(this ControllerBase controller, IFormFile file, string path, string folderName, string fileName)
        {
            if (file.Length == 0) return "";
            
            string newPath = Path.Combine(path, folderName);
            if (!Directory.Exists(newPath)) Directory.CreateDirectory(newPath);

            var _fileName = ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Trim('"');            
            var ext = Path.GetExtension(_fileName);
            if (ext.Replace(".", "").ToLower() != "pdf")
            {
                return "Error: Document format is incorrect, the file must be in PDF format.";
            }
            var fullPath = Path.Combine(newPath, fileName + ext);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fileName + ext;
        }

        public static string UploadFile(this ControllerBase controller, IFormFile file)
        {
            if (file.Length == 0)
                return null;

            // Tentukan path untuk folder UploadTemp
            var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "UploadTemp");

            // Jika folder UploadTemp belum ada, buat foldernya
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }
            var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "___" + ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Trim('"');

            var fullPath = Path.Combine(uploadPath, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fullPath;

        }
        public static string Uploadignature(this ControllerBase controller, IFormFile file)
        {
            if (file.Length == 0)
                return null;

            // Tentukan path untuk folder UploadTemp
            var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "Signature");

            // Jika folder UploadTemp belum ada, buat foldernya
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }
            var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "___" + ContentDispositionHeaderValue.Parse(file.ContentDisposition).FileName.Trim('"');

            var fullPath = Path.Combine(uploadPath, fileName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            return fileName;

        }
    }
}
