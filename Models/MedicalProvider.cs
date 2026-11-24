using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class MedicalProvider:IModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }        
        public string Address { get; set; }
        public string ContactNumber { get; set; }
        public string ContactName { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }    
    }
}
