using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class Department:IModel
    {
        public Guid Id { get; set; }
        public Division Division { get; set; }
        public Guid? DivisionId { get; set; }
        public string Name { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }    
    }
}
