using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZKTecoService.Entity
{
    [Table("T_FINGER", Schema = "ZKTECO")]
    public class TFinger
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("USERID")]
        public int UserId { get; set; }
        [Column("STAFFID")]
        public string StaffId { get; set; }
        public string StaffName { get; set; }
        [Column("FINGER_INDEX")]
        public int FingerIndex { get; set; }

        [Column("FINGER")]
        public string Finger { get; set; }
        public byte[] FingerTemplate { get; set; }
        [Column("FINGER_INDEX1")]
        public string FingerIndex1 { get; set; }
        [Column("FINGER1")]
        public Byte[] Finger1 { get; set; }
        [Column("FINGER_INDEX2")]
        public string FingerIndex2 { get; set; }

        [Column("FINGER2")]
        public Byte[] Finger2 { get; set; }

        [Column("IDATE")]
        public DateTime? InsertDate { get; set; }
        public TUser User { get; set; }


        public string UserName { get; set; }
        public string Status { get; set; }
        public string NID { get; set; }
        public string Remarks { get; set; }
        public string LocationName { get; set; }
        public string Department { get; set; }
        public string BUName { get; set; }
        public string Section { get; set; }
    }
}
