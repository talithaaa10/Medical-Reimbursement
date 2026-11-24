using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public  class EmployeeFamily:IModel
    {
        public Guid Id { get; set; }
        public Employee Employee { get; set; }
        public Guid? EmployeeId { get; set; }
        public FamilyRelation FamilyRelation { get; set; }
        public Guid? FamilyRelationId { get; set; }
        public string Name { get; set; }
        public int? Age { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
        public DateTime? BirthDate { get; set; }
    }
}
