using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class ReimbursementLimit : IModel
    {
        public Guid Id { get; set; }
        public string FiscalYear { get; set; }
        public Employee Employee { get; set; }
        public Guid? EmployeeId { get; set; }
        //public string EmployeeCode { get; set; }
        [Precision(18, 4)]
        public decimal RemainingLimit { get; set; }     
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}
