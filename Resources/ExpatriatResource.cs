using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ExpatriatResource
    {
        public Guid Id { get; set; }
        public Guid? EmployeeId { get; set; }

        [Mapping("Employee.EmployeeNo")]
        public string EmployeeNo { get; set; }

        [Mapping("Employee.EmployeeName")]
        public string EmployeeName { get; set; }

        [Mapping("Employee.OuCode")]
        public string OuCode { get; set; }

        [Mapping("Employee.Grade.Name")]
        public string Grade { get; set; }
        public Guid? GradeId { get; set; }

        [Mapping("Employee.CostCenter.Name")]
        public string CostCenter { get; set; }
        public Guid? CostCenterId { get; set; }

        [Mapping("Employee.Directorate.Name")]
        public string Directorate { get; set; }
        public Guid? DirectorateId { get; set; }

        [Mapping("Employee.Division.Name")]
        public string Division { get; set; }
        public Guid? DivisionId { get; set; }

        [Mapping("Employee.Department.Name")]
        public string Department { get; set; }
        public Guid? DepartmentId { get; set; }

        [Mapping("Employee.Section.Name")]
        public string Section { get; set; }
        public Guid? SectionId { get; set; }

        [Mapping("Employee.YearlyBudget")]
        [Precision(18, 4)]
        public decimal YearlyBudget { get; set; }

        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }

        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }

        [NotMappedToModel]
        public string CreatedBy { get; set; }

        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }
}
