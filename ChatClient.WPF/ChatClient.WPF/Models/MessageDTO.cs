using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatClient.WPF.Models
{
    public class MessageDTO
        {
            public int SenderId { get; set; }
            public string MessageText { get; set; }
            public DateTime SentAt { get; set; }
        }
}
