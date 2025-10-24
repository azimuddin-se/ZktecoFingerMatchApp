using System.Data.Common;
using System.Data;
using Oracle.ManagedDataAccess.Client;
using System.Configuration;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System;

namespace ZKTecoService.Service
{
    public class DataAccessManager
    {

        //private IConfiguration Configuration;
        //public DataAccessManager(IConfiguration _configuration)
        //{
        //    Configuration = _configuration;
        //    //
        //}       

        //public DbConnection GetConnection()
        //{
        //    return new OracleConnection(Configuration.GetConnectionString("OracleDb"));
        //}
        private const string ConnString = "User Id=HRIS;Password=HRISW19PRG;Data Source=172.17.2.134:1521/PRAN";
        public DbConnection GetConnection() => new OracleConnection(ConnString);

        public DbCommand GetDBCommand(bool beginTransaction, IsolationLevel isolationLevel)
        {
            var connection = GetConnection();
            connection.Open();

            var command = connection.CreateCommand();
            if (beginTransaction)
            {
                var transaction = connection.BeginTransaction(isolationLevel);
                command.Transaction = transaction;
            }

            return command;
        }
        public void ExecuteNonQuery(DbCommand command, string procedureName, CommandType commandType, List<OracleParameter> parameters)
        {
            command.CommandText = procedureName;
            command.CommandType = commandType;

            foreach (var param in parameters)
            {
                command.Parameters.Add(param);
            }

            command.ExecuteNonQuery();
        }
       
        
        public DbDataReader ExecuteReader(DbCommand command, string procedureName, CommandType commandType, List<OracleParameter> parameters)
        {
            command.CommandText = procedureName;
            command.CommandType = commandType;

            foreach (var param in parameters)
            {
                command.Parameters.Add(param);
            }

            return command.ExecuteReader(CommandBehavior.CloseConnection);
        }

        public void Terminate(DbCommand command)
        {
            try
            {
                command?.Connection?.Close();
                command?.Dispose();
            }
            catch (Exception ex)
            {
                // Optionally log exception
            }
        }
    }
}
