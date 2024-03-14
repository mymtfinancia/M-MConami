using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Runtime.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace taurus_cm.Helpers
{
    public static class MenuHelper
    {
        public static string NavItemMode(ViewContext context, string area, string controller, string action)
        {
            if(string.IsNullOrEmpty(area))
                return "";
            if (string.IsNullOrEmpty(controller))
                return "";
            if (string.IsNullOrEmpty(action))
                return "";

            string currentArea = context.RouteData.Values["area"] + "";
            string currentController = context.RouteData.Values["controller"] + "";
            string currentAction = context.RouteData.Values["action"] + "";

            if (area.ToLower().Equals(currentArea.ToLower())
                && controller.ToLower().Equals(currentController.ToLower())
                && action.ToLower().Equals(currentAction.ToLower()))
            {
                return "active";
            }                

            return "";
        }

        public static string NavSideMode(ViewContext context, string area, string controller)
        {
            if (string.IsNullOrEmpty(area))
                return "";
            if (string.IsNullOrEmpty(controller))
                return "";

            string currentArea = context.RouteData.Values["area"] + "";
            string currentController = context.RouteData.Values["controller"] + "";

            if (area.ToLower().Equals(currentArea.ToLower()) && controller.ToLower().Equals(currentController.ToLower()))
            {
                return "open active";
            }

            return "";
        }
    }
}
