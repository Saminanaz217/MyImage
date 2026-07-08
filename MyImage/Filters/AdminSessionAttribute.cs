using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;

namespace MyImage.Filters
{
    public class AdminSessionAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // Allow access to Login and Signup actions so the admin can log in or register
            var action = context.ActionDescriptor.RouteValues["action"]?.ToLower();
            if (action == "login" || action == "signup")
            {
                base.OnActionExecuting(context);
                return;
            }

            var adminId = context.HttpContext.Session.GetString("AdminId");
            if (string.IsNullOrEmpty(adminId))
            {
                // Not logged in — redirect to the admin login page
                context.Result = new RedirectToActionResult("Login", "Admin", null);
                return;
            }

            base.OnActionExecuting(context);
        }
    }
}
