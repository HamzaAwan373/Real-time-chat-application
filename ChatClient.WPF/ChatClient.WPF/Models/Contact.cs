using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatClient.WPF.Models
{
    public class Contact
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        //public string LastMessage { get; set; }
        public int UnreadCount { get; set; }
    }
}
