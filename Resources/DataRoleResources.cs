using System;
using System.Collections.Generic;

namespace MedicalReimbursement.Resources
{
    public class DataRoleResponseResource
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Division { get; set; }
        public string RoleName { get; set; }
        public string DepartmentNames { get; set; }
        public string PersonNames { get; set; }
        public bool IsPersonAccess { get; set; }
        public bool ShowPersonOption { get; set; }

        public List<DepartmentItemResource> Departments { get; set; } = new List<DepartmentItemResource>();
        public List<PersonItemResource> Persons { get; set; } = new List<PersonItemResource>();
    }

    public class DepartmentItemResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsChecked { get; set; }
    }

    public class PersonItemResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsChecked { get; set; }
    }

    public class SaveDataRoleRequestResource
    {
        public Guid? Id { get; set; }
        public Guid? UserId { get; set; }
        public string UserName { get; set; }
        public bool IsPersonAccess { get; set; }

        public List<Guid> SelectedDepartmentIds { get; set; } = new List<Guid>();
        public List<Guid> SelectedUserIds { get; set; } = new List<Guid>();
    }

    public class DataRoleFormDataResource
    {
        public Guid? Id { get; set; }
        public Guid? UserId { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public bool IsPersonAccess { get; set; }

        public List<DepartmentItemResource> Departments { get; set; } = new List<DepartmentItemResource>();
        public List<PersonItemResource> Persons { get; set; } = new List<PersonItemResource>();
    }
}