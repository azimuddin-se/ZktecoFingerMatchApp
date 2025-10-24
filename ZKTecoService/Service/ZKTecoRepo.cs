using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;
using ZKTecoService.Entity;
using ZKTecoService.IService;
using System.IO;
using Oracle.ManagedDataAccess.Types;

namespace ZKTecoService.Service
{
    public class ZKTecoRepo : IZKTecoRepo
    {
        private readonly DataAccessManager _dataAccessManager;
        public ZKTecoRepo(DataAccessManager dataAccessManager)
        {
            _dataAccessManager = dataAccessManager;
        }

        private static string ReadClobAsString(OracleDataReader dr, int ordinal)
        {
            // With Managed ODP.NET just use OracleString:
            OracleString oraStr = dr.GetOracleString(ordinal);
            return oraStr.IsNull ? null : oraStr.Value;
        }
        public List<TFinger> GetFingerList(string Location)
        {
            var fingerList = new List<TFinger>(110_000);   // Pre-size for performance

            try
            {
                var dbCommand = _dataAccessManager.GetDBCommand(false, IsolationLevel.ReadCommitted);
                var parameters = new List<OracleParameter>
                {
                     new OracleParameter("pMODE", OracleDbType.Varchar2, "1", ParameterDirection.Input),
                     new OracleParameter("VPARAM1", OracleDbType.Varchar2, Location, ParameterDirection.Input),
                    new OracleParameter("p_result_set_cur", OracleDbType.RefCursor, DBNull.Value, ParameterDirection.Output)
                };
                // Set fetch optimization BEFORE executing reader
                ((OracleCommand)dbCommand).InitialLOBFetchSize = -1; // fetch whole BLOBs
                ((OracleCommand)dbCommand).FetchSize = 1024 * 1024;  // e.g., 1MB per roundtrip
                var drBase = _dataAccessManager.ExecuteReader(
                    dbCommand,
                    "ZKTECO.GET_FINGER_LIST",
                    CommandType.StoredProcedure,
                    parameters
                );
                var dr = (OracleDataReader)drBase;
                int idOrd = dr.GetOrdinal("ID");
                int userIdOrd = dr.GetOrdinal("USERID");
                int fiIdxOrd = dr.GetOrdinal("FINGER_INDEX");
                int fingerOrd = dr.GetOrdinal("FINGER");
                int idateOrd = dr.GetOrdinal("IDATE");


                while (dr.Read())
                {
                    fingerList.Add(new TFinger
                    {
                        Id = dr.GetInt32(idOrd),
                        UserId = dr.GetInt32(userIdOrd),
                        FingerIndex = dr.GetInt32(fiIdxOrd),
                        Finger = ReadClobAsString(dr, fingerOrd),
                        InsertDate = dr.IsDBNull(idateOrd) ? (DateTime?)null : dr.GetDateTime(idateOrd)
                    });
                }
                _dataAccessManager.Terminate(dbCommand);
            }
            catch (Exception ex)
            {

            }
            return fingerList;
        }
        public TFinger GetFingerDetails(int UserId)
        {
            TFinger finger = new TFinger();
            try
            {
                var dbCommand = _dataAccessManager.GetDBCommand(false, IsolationLevel.ReadCommitted);
                var parameters = new List<OracleParameter>
                {
                    new OracleParameter("pMODE", OracleDbType.Varchar2, "2", ParameterDirection.Input),
                    new OracleParameter("VPARAM1", OracleDbType.Varchar2, UserId, ParameterDirection.Input),
                    new OracleParameter("p_result_set_cur", OracleDbType.RefCursor, DBNull.Value, ParameterDirection.Output)
                };
                using (DbDataReader dr = _dataAccessManager.ExecuteReader(dbCommand, "ZKTECO.GET_FINGER_LIST", CommandType.StoredProcedure, parameters))
                {
                    if (dr.Read())
                    {
                        finger.Id = Convert.ToInt32(dr["ID"]);
                        finger.UserId = Convert.ToInt32(dr["USERID"]);
                        finger.FingerIndex = Convert.ToInt32(dr["FINGER_INDEX"]);
                        finger.Finger = dr["FINGER"].ToString();
                        finger.InsertDate = Convert.ToDateTime(dr["IDATE"]);
                        finger.StaffId = dr["STAFFID"].ToString();
                        finger.UserName = dr["UNAME"].ToString();
                        finger.Status = dr["STATUS"].ToString();
                        finger.NID = dr["NID"].ToString();
                        finger.Remarks = dr["REMARKS"].ToString();
                        finger.LocationName = dr["LOCATIONNAME"].ToString();
                        finger.Department = dr["DEPARTMENT"].ToString();
                        finger.BUName = dr["BUNAME"].ToString();
                        finger.Section = dr["SECTION"].ToString();
                    }
                }
                _dataAccessManager.Terminate(dbCommand);
            }
            catch (Exception ex)
            {

            }
            return finger;
        }
    }
}
