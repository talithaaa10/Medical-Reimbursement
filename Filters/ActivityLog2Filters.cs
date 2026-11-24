using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Filters
{
    public class ActivityLog2Filter : IAsyncActionFilter
    {
        private readonly DataContext _db;


        public ActivityLog2Filter(DataContext db)
        {
            _db = db;
        }

        public async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            var skipActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "GetList",
            };
            // 🛑 Skip kalau ada attribute
            if (context.ActionDescriptor.EndpointMetadata
                .Any(m => m is SkipActivityLog2Attribute))
            {
                await next();
                return;
            }


            var http = context.HttpContext;

            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();

            if (skipActions.Contains(action))
            {
                await next();
                return;
            }


            // Jalankan action terlebih dahulu
            var executedContext = await next();

            var response = executedContext.HttpContext.Response;

            var isSuccess =
                executedContext.Exception == null &&
                response.StatusCode is >= 200 and < 300;

            var message = ResolveMessage(executedContext, out isSuccess);



            // 🎯 Username RESOLVER (executed first)
            var username =
                executedContext.HttpContext.User.Identity?.IsAuthenticated == true
                    ? executedContext.HttpContext.User.Identity.Name
                    : ResolveUsernameFromRequest(context);

            // 🌐 IP Address
            var ipAddress = ResolveIpAddress(http);

            // 🔁 Request Type (GET, POST, PUT, DELETE, dll)
            var requestType = http.Request.Method;

            var log = new ActivityLog2
            {
                Activity = action,
                Function = controller,
                Username = username,
                Timestamp = DateTime.Now,
                IsSuccessful = isSuccess,
                Message = message,
                IPAddress = ipAddress,
                RequestType = requestType
            };

            _db.ActivityLog2.Add(log);
            await _db.SaveChangesAsync();
        }

        private string ResolveUsernameFromRequest(ActionExecutingContext context)
        {
            //if (!context.ActionArguments.Any())
            //    return "Anonymous";

            var controller = context.RouteData.Values["controller"]?.ToString();
            var action = context.RouteData.Values["action"]?.ToString();
            if (controller == "Home" && action == "Login")
            {
                var username = context.ActionArguments.Where(x => x.Key == "userName").Select(x => x.Value).FirstOrDefault();
                if (username != null)
                    return username.ToString();
                return "Anonymous";
            }

            foreach (var arg in context.ActionArguments)
            {
                if (arg.Value == null) continue;

                var prop = arg.GetType().GetProperty("Username");
                if (prop != null)
                {
                    return prop.GetValue(arg)?.ToString() ?? "Anonymous";
                }
            }

            return "Anonymous";
        }

        private string ResolveMessage(ActionExecutedContext context, out bool isSuccess)
        {
            // 💥 Exception always wins
            if (context.Exception != null)
            {
                isSuccess = false;
                return context.Exception.GetBaseException().Message;
            }

            // 🎯 ViewResult (login, validation errors)
            if (context.Result is ViewResult view)
            {
                // ViewBag.ErrorMessage
                if (view.ViewData.ContainsKey("ErrorMessage"))
                {
                    isSuccess = false;
                    return view.ViewData["ErrorMessage"]?.ToString() ?? "Operation failed";
                }

                // ModelState errors
                if (!view.ViewData.ModelState.IsValid)
                {
                    isSuccess = false;
                    var errors = view.ViewData.ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage);

                    return string.Join(" | ", errors);
                }
            }

            // ❌ Status code based failure
            if (context.Result is StatusCodeResult scr && scr.StatusCode >= 400)
            {
                isSuccess = false;
                return $"Request failed (HTTP {scr.StatusCode})";
            }

            if (context.Result is BadRequestObjectResult br && br.StatusCode >= 400)
            {
                isSuccess = false;
                return $"Request failed (HTTP {br.Value})";
            }

            // ✅ Handle OkObjectResult dengan reflection (aman untuk anonymous object)
            if (context.Result is OkObjectResult ok && ok.Value != null)
            {
                var valueType = ok.Value.GetType();

                // Cek property "Status"
                var statusProp = valueType.GetProperty("Status") ?? valueType.GetProperty("status");
                if (statusProp != null)
                {
                    var statusValue = statusProp.GetValue(ok.Value)?.ToString()?.ToLower();
                    if (statusValue == "error" || statusValue == "failed")
                    {
                        isSuccess = false;

                        var messageProp = valueType.GetProperty("Mesage") ?? valueType.GetProperty("mesage");
                        var message = messageProp?.GetValue(ok.Value)?.ToString() ?? "Operation failed";

                        return message;
                    }
                }

                // Cek property "Success" (boolean)
                var successProp = valueType.GetProperty("Success") ?? valueType.GetProperty("success");
                if (successProp != null && successProp.PropertyType == typeof(bool))
                {
                    var successValue = (bool)successProp.GetValue(ok.Value);
                    if (!successValue)
                    {
                        isSuccess = false;

                        var messageProp = valueType.GetProperty("Message") ?? valueType.GetProperty("message");
                        var message = messageProp?.GetValue(ok.Value)?.ToString() ?? "Operation failed";

                        return message;
                    }
                }
            }

            // ✅ Success
            isSuccess = true;
            return "Success";
        }
        //private string ResolveMessage(ActionExecutedContext context, out bool isSuccess)
        //{
        //    // 💥 Exception always wins
        //    if (context.Exception != null)
        //    {
        //        isSuccess = false;
        //        return context.Exception.GetBaseException().Message;
        //    }

        //    // 🎯 ViewResult (login, validation errors)
        //    if (context.Result is ViewResult view)
        //    {
        //        // ViewBag.ErrorMessage
        //        if (view.ViewData.ContainsKey("ErrorMessage"))
        //        {
        //            isSuccess = false;
        //            return view.ViewData["ErrorMessage"]?.ToString() ?? "Operation failed";
        //        }

        //        // ModelState errors
        //        if (!view.ViewData.ModelState.IsValid)
        //        {
        //            isSuccess = false;
        //            var errors = view.ViewData.ModelState.Values
        //                .SelectMany(v => v.Errors)
        //                .Select(e => e.ErrorMessage);

        //            return string.Join(" | ", errors);
        //        }
        //    }

        //    // ❌ Status code based failure
        //    if (context.Result is StatusCodeResult scr && scr.StatusCode >= 400)
        //    {
        //        isSuccess = false;
        //        return $"Request failed (HTTP {scr.StatusCode})";
        //    }

        //    if (context.Result is BadRequestObjectResult br && br.StatusCode >= 400)
        //    {
        //        isSuccess = false;
        //        return $"Request failed (HTTP {br.Value})";
        //    }

        //    if (context.Result is OkObjectResult ok && ok.Value is ProcessResultResource pr && pr.Status == "Failed")
        //    {
        //        isSuccess = false;
        //        var error = "";
        //        foreach (var message in pr.Messages)
        //        {
        //            error += $", {message}";
        //        }
        //        return $"Request failed ( {error})";
        //    }            


        //    // ✅ Success
        //    isSuccess = true;
        //    return "Success";
        //}

        private string ResolveIpAddress(HttpContext context)
        {
            // Prioritas 1: X-Forwarded-For
            var xForwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(xForwardedFor))
            {
                // Bisa berisi: "clientIp, proxy1, proxy2"
                return xForwardedFor.Split(',').First().Trim();
            }

            // Prioritas 2: X-Real-IP (nginx)
            var xRealIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(xRealIp))
            {
                return xRealIp;
            }

            // Fallback terakhir
            return context.Connection.RemoteIpAddress?.ToString();
        }


    }
}
