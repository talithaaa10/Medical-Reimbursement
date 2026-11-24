using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class RoleResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool SuperUser { get; set; }
        public bool IsHelpdesk { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [Mapping("CreatedBy.Name")]
        public string CreatedBy { get; set; }
        [Mapping("UpdatedBy.Name")]
        public string UpdatedBy { get; set; }
    }
    public class RoleDetailResource
    {
        public Guid Id { get; set; }
        [Mapping("Role.Name")]
        public string RoleName { get; set; }
        [Mapping("Role.SuperUser")]
        public bool SuperUser { get; set; }
        public Guid? RoleId { get; set; }
        [Mapping("Menu.MenuName")]
        public string MenuName { get; set; }
        public Guid? MenuId { get; set; }
        [Mapping("Menu.MenuController")]
        public string MenuController { get; set; }
        [Mapping("Menu.MenuAction")]
        public string MenuAction { get; set; }
        [Mapping("Menu.MenuIcon")]
        public string MenuIcon { get; set; }
        [Mapping("Menu.MenuSeq")]
        public int MenuSeq { get; set; }
        [Mapping("Menu.Type")]
        public string Type { get; set; }

        public string MenuAccess { get; set; }
        public Guid? OriParentId { get; set; }
        public Guid? ParentId { get; set; }
        public bool Active { get; set; }
    }
    public class RoleDetailMenuResource
    {
        public Guid Id { get; set; }
        [Mapping("Menu.MenuName")]
        public string? MenuName { get; set; }
        [Mapping("Menu.MenuController")]
        public string MenuController { get; set; }
        [Mapping("Menu.MenuAction")]
        public string? MenuAction { get; set; }
        [Mapping("Menu.MenuIcon")]
        public string? MenuIcon { get; set; }
        [Mapping("Menu.MenuSeq")]
        public int MenuSeq { get; set; }

        public string? MenuAccess { get; set; }
        public Guid? OriParentId { get; set; }
        public Guid? ParentId { get; set; }
        [Mapping("Menu.Parent.MenuName")]
        public string ParentName { get; set; }
        public bool Active { get; set; }
        public bool SuperUser { get; set; }
        public string Type { get; set; }
        public List<RoleDetailMenuResource> Children { get; set; } = new();
    }

    public class RoleMenuDto
    {
        public bool SuperUser { get; set; }
        public string Type { get; set; } = default!;
        public Guid Id { get; set; }
        public Guid RoleId { get; set; }
        public string MenuName { get; set; } = default!;
        public string MenuArea { get; set; }
        public string MenuController { get; set; }
        public string MenuAction { get; set; }
        public string MenuIcon { get; set; } = default!;
        public int MenuSeq { get; set; }
        public string MenuAccess { get; set; } = default!; // "Not Authorized", dll.
        public Guid? OriParentId { get; set; }
        public Guid? ParentId { get; set; }
        public bool Active { get; set; }
        public string ParentName { get; set; }
    }
}
