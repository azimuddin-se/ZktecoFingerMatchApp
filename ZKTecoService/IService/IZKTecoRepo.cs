using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZKTecoService.Entity;

namespace ZKTecoService.IService
{
    public interface IZKTecoRepo
    {
        List<TFinger> GetFingerList(string Loc);
        TFinger GetFingerDetails(int UserId);
    }
}
