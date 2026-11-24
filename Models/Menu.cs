using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class Menu : IModel
    {
        public Guid Id { get; set; }
        public Menu Parent { get; set; }
        public Guid? ParentId { get; set; }
        public string MenuName { get; set; }
        public string MenuArea { get; set; }
        public string MenuController { get; set; }
        public string MenuAction { get; set; }
        public string Type { get; set; }
        public int MenuSeq { get; set; }
        public string MenuIcon { get; set; }
        public bool Active { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }        
        public string CreatedBy { get; set; }        
        public string UpdatedBy { get; set; }

    }
}
