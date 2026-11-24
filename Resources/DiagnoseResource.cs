using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class DiagnoseResource
    {
        public Guid Id { get; set; }
        [Mapping("DiseaseCategory.Name")]
        public string DiseaseCategory { get; set; }
        public Guid? DiseaseCategoryId { get; set; }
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
