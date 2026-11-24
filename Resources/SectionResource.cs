using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class SectionResource
    {
        public Guid Id { get; set; }
        [Mapping("Department.Name")]
        public string Department { get; set; }
        public Guid? DepartmentId { get; set; }
        public string Name { get; set; }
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
