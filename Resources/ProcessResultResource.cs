using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ProcessResultResource
    {
        public string Status { get; set; }
        public Guid? DocId { get; set; }
        public List<string> Messages { get; set; }
        public List<string> Message => Messages;
        public object Data { get; set; }

        public ProcessResultResource()
        {
            Status = "Success";
            Messages = new List<string>();
        }
    }
}
