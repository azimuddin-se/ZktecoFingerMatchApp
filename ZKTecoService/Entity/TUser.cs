using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZKTecoService.Entity
{
    [Table("T_USER", Schema = "ZKTECO")]
    public class TUser
    {
        [Key]
        [Column("ID")]
        public int Id { get; set; }

        [Column("BUID")]
        public int? BuId { get; set; } = 0;

        [Column("DEPTID")]
        public int? DeptId { get; set; } = 0;

        [Column("SECTIONID")]
        public int? SectionId { get; set; } = 0;

        [Column("USER_NAME")]
        public string UserName { get; set; }

        [Column("STAFFID")]
        public string StaffId { get; set; }

        [Column("CARDNO")]
        public string CardNo { get; set; }

        [Column("PASSWRD")]
        public string Password { get; set; }

        [Column("FLAG")]
        public int? Flag { get; set; } = 0;

        [Column("PRIVILAGED")]
        public int? Privileged { get; set; } = 0;

        [Column("IDATE")]
        public DateTime? InsertDate { get; set; } = DateTime.Now;

        [Column("ISACTIVE")]
        public int? IsActive { get; set; } = 1;

        [Column("LOCATIONID")]
        public int? LocationId { get; set; }

        [Column("SUID")]
        public int? SuId { get; set; } = 0;

        [Column("GENDERID")]
        public int? GenderId { get; set; } = 1;

        [Column("EMPSTATUSID")]
        public int? EmpStatusId { get; set; } = 0;

        [Column("TSTATUS")]
        public int? TStatus { get; set; } = 0;

        [Column("NID")]
        public string NId { get; set; }

        [Column("REMARKS")]
        public string Remarks { get; set; }

        [Column("BIRTHCERTIFICATE")]
        public string BirthCertificate { get; set; }

        // Navigation property – one user can have many finger templates
        public ICollection<TFinger> Fingers { get; set; } = new HashSet<TFinger>();

    }
}
