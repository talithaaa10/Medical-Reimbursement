namespace MedicalReimbursement.Resources
{
    public class ButtonPermission
    {
        public Guid RoleId { get; set; }
        public Guid OriParentId { get; set; }
        public string ButtonName { get; set; }
        public int Sequence { get; set; }
    }
}
