using System.Data.Common;
using Microsoft.Data.SqlClient;
using QLThueDoCuoi.Data;
namespace QLThueDoCuoi.Repositories;
public sealed class NhanVienDb(KetNoiDatabase db)
{
 public DbConnection OpenConnection() => db.TaoKetNoi(SqlClientFactory.Instance);
 public static DbCommand Cmd(DbConnection c, DbTransaction? t,string sql,params (string,object?)[] args){var cmd=c.CreateCommand();cmd.Transaction=t;cmd.CommandText=sql;foreach(var (key,value) in args){var a=cmd.CreateParameter();a.ParameterName=key;a.Value=value??DBNull.Value;cmd.Parameters.Add(a);}return cmd;}
 public async Task<List<Dictionary<string,object?>>> Query(string sql,params (string,object?)[] args){await using var c=OpenConnection();await c.OpenAsync();return await Rows(c,null,sql,args);}
 public async Task<int> Execute(string sql,params (string,object?)[] args){await using var c=OpenConnection();await c.OpenAsync();return await Execute(c,null,sql,args);}
 public static async Task<List<Dictionary<string,object?>>> Rows(DbConnection c,DbTransaction? t,string sql,params (string,object?)[] args){await using var cmd=Cmd(c,t,sql,args);await using var r=await cmd.ExecuteReaderAsync();var list=new List<Dictionary<string,object?>>();while(await r.ReadAsync()){var row=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);list.Add(row);}return list;}
 public static async Task<int> Execute(DbConnection c,DbTransaction? t,string sql,params (string,object?)[] args){await using var cmd=Cmd(c,t,sql,args);return await cmd.ExecuteNonQueryAsync();}
}
