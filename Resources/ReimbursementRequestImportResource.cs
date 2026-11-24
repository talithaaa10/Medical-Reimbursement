using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ReimbursementRequestImportResource
    {
        public string EmployeeNo { get; set;  }
        public string PatientName { get; set;  }
        public string InvoiceNumber { get; set; }
        public string HospitalName { get; set; }
        public decimal Amount { get; set; }
        public DateTime InvoiceDate { get; set; }
    }
}
