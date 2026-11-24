using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class Employee:IModel
    {
        public Guid Id { get; set; }
        public string EmployeeNo { get; set; }
        public string EmployeeName { get; set; }
        public string OuCode { get; set; }
        public Grade Grade { get; set; }
        public Guid? GradeId { get; set; }
        public CostCenter CostCenter { get; set; }
        public Guid? CostCenterId { get; set; }
        public Directorate Directorate { get; set; }
        public Guid? DirectorateId { get; set; }
        public Division Division { get; set; }
        public Guid? DivisionId { get; set; }
        public Department Department { get; set; }
        public Guid? DepartmentId { get; set; }
        public Section Section { get; set; }
        public Guid? SectionId { get; set; }
        [Precision(18, 4)]
        public decimal YearlyBudget { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
        public DateTime? BirthDate { get; set; }
    }

}
