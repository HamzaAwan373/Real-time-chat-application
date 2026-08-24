using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatClient.WPF.Models
{
    public class MarkReadDto
    {
        public int UserId { get; set; }
        public int ContactId { get; set; }
    }
}
