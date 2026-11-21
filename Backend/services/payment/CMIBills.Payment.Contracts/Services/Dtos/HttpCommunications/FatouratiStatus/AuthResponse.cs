using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus
{
    public class AuthResponse
    {
        public string Status { get; set; }
        public List<string> Messages { get; set; }
        public object Model { get; set; }
        public string Complement { get; set; }
    }
}
