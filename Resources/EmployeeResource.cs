using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class EmployeeResource
    {
        public Guid Id { get; set; }
        [RegularExpression(@"^[0-9]+$", ErrorMessage = "Employee Number must contain numbers only.")]
        public string EmployeeNo { get; set; }
        public string EmployeeName { get; set; }
        public string OuCode { get; set; }
        [Mapping("Grade.Name")]
        public string Grade { get; set; }
        public Guid? GradeId { get; set; }
        [Mapping("CostCenter.Name")]
        public string CostCenter { get; set; }
        public Guid? CostCenterId { get; set; }
        [Mapping("Directorate.Name")]
        public string Directorate { get; set; }
        public Guid? DirectorateId { get; set; }
        [Mapping("Division.Name")]
        public string Division { get; set; }
        public Guid? DivisionId { get; set; }
        [Mapping("Department.Name")]
        public string Department { get; set; }
        public Guid? DepartmentId { get; set; }
        [Mapping("Section.Name")]
        public string Section { get; set; }
        public Guid? SectionId { get; set; }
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
