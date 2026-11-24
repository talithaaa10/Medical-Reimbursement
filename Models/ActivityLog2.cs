using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class ActivityLog2
    {
        public Guid Id { get; set; }
        public string Activity { get; set; }
        public string Function { get; set; }
        public string Username { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsSuccessful { get; set; }
        public string Message { get; set; }
        public string IPAddress { get; set; }
        public string RequestType { get; set; }
    }
}
