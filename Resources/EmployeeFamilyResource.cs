using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class EmployeeFamilyResource
    {
        public Guid Id { get; set; }
        [Mapping("Employee.EmployeeName")]
        public string EmployeeName { get; set; }
        [Mapping("Employee.EmployeeNo")]
        public string EmployeeNo { get; set; }
        public Guid? EmployeeId { get; set; }
        [Mapping("FamilyRelation.Code")]
        public string RelationCode { get; set; }
        [Mapping("FamilyRelation.Name")]
        public string RelationName { get; set; }
        [Mapping("FamilyRelation.MRFlag")]
        public bool MRFlag { get; set; }
        public Guid? RelationId { get; set; }
        public string Name { get; set; }
        public int? Age { get; set; }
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
