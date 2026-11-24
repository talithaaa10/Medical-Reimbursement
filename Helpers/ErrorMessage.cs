using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Helpers
{
    public static class ErrorMessage
    {
        public static string ErrUnauthorized = "You do not have the necessary authorization to access this resource. Please contact your administrator if you believe this is an error.";

        public static string SetErrorRequired(string field)
        {
            return $"{field} is required. Please fill in the code field.";
        }
        public static string SetErrorExists(string field)
        {
            return $"Duplicate entry detected. The {field} you entered is already in use.";
        }

    }
}
