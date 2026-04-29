using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TMPLab2
{
    public class Page
    {
        public int AbsoluteNumber { get; set; }
        public bool Modified { get; set; }
        public DateTime LoadTime { get; set; }
        public byte[] Bitmap { get; set; }
        public byte[] Data { get; set; }

        public Page(string type)
        {
            if (type == "I")
            {
                Bitmap = new byte[16];
                Data = new byte[512];
                Modified = false;
                LoadTime = DateTime.Now;
            }
            else if (type == "C")
            {
                Bitmap = new byte[16];
                Data = new byte[512];
                Modified = false;
                LoadTime = DateTime.Now;
            }
        }

        public Page(string type, int PageSize)
        {
            if (type == "C")
            {
                Bitmap = new byte[16];
                Data = new byte[PageSize];
                Modified = false;
                LoadTime = DateTime.Now;
            }
        }
    }
}
