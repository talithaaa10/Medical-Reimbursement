using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public  class MenuResource
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        [Mapping("Parent.MenuName")]
        public string Parent { get; set; }
        public string MenuName { get; set; }
        public string MenuArea { get; set; }
        public string MenuController { get; set; }
        public string MenuAction { get; set; }
        public string Type { get; set; }
        public int MenuSeq { get; set; }
        public string MenuIcon { get; set; }
        public bool Active { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        //[Mapping("CreatedBy.Name")]
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        //[Mapping("UpdatedBy.Name")]
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }
}
