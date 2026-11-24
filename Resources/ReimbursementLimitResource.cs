using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ReimbursementLimitResource
    {
        public Guid Id { get; set; }
        public string FiscalYear { get; set; }
        public Guid? EmployeeId { get; set; }
        [Mapping("Employee.EmployeeNo")]
        public string EmployeeCode { get; set; }
        [Mapping("Employee.EmployeeName")]
        public string EmployeeName { get; set; }
        [Mapping("Employee.Division.Name")]
        public string EmployeeDivision { get; set; }
        [Mapping("Employee.Department.Name")]
        public string EmployeeDepartment { get; set; }
        public decimal RemainingLimit { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
        [NotMappedToModel]
        public decimal YearlyBudget { get; set; }

        [NotMappedToModel]
        public decimal FrameBudget { get; set; }
        [NotMappedToModel]
        public decimal GlassBudget { get; set; }

        [NotMappedToModel]
        public DateTime? LastFrameClaim { get; set; }

        [NotMappedToModel]
        public DateTime? LastGlassClaim { get; set; }
    }
}
