using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChatClient.WPF.Common
{
    public class Request<T>
    {
        public string Type { get; set; }
        public T Data { get; set; }
    }
}
