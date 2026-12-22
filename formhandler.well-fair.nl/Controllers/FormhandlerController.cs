using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Data;
using Microsoft.Data.SqlClient;



using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;


namespace formhandler.well_fair.nl.Controllers
{
    [ApiController]
    [Route("")]
    public class FormhandlerController : ControllerBase
    {


        string _connectionString = ""; 

        public FormhandlerController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("MainConnection");
        }
        [HttpGet]
        [Route("recentresults")]
        public async Task<IActionResult> RecentResults()
        {
            try
            {
                //using (StreamReader reader = new StreamReader(Request.Body, Encoding.UTF8))
                //{
                //    string data = await reader.ReadToEndAsync();

                //    if (string.IsNullOrEmpty(data))
                //    {
                //        return BadRequest("Request body is empty");
                //    }

                    using (SqlConnection con = new SqlConnection(_connectionString))
                    {


                    string ?stringresult="";
                    await con.OpenAsync();
                    SqlCommand cmd = new SqlCommand("spRecentFormResultsJson", con);
                    cmd.CommandType = CommandType.StoredProcedure;
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (reader.Read())
                        {
                            stringresult += System.String.Format("{0}", reader[0]);
                        }
                    }
                    string indented = Helpers.FormatJson(stringresult);
                    return Ok(indented);
                    }
                 
            }
            catch (Exception ex)
            {
                return BadRequest ( ex.Message);
            }
        }




    [HttpPost]
    [Route("postform/{formname}")]
        public async Task<IActionResult> FormData(string formname, string token, [FromBody] object data)
        {

             //DataSet ds2 = new DataSet("PostFormDataResult");
            int retries = 5;
            string msg = "";

            while (retries > 0)
            {
                //ds2 = new DataSet("PostFormDataResult");
                try
                {
                    using (SqlConnection con = new SqlConnection(_connectionString))
                    {
                        SqlCommand cmd = new SqlCommand("spSubmitFormDataV2", con);
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("name", formname);
                        cmd.Parameters.AddWithValue("data", data.ToString());
                        cmd.Parameters.AddWithValue("token", token);

                        SqlParameter resultParameter = new SqlParameter("result", SqlDbType.NVarChar, -1);
                        resultParameter.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(resultParameter );

                        SqlParameter okParameter = new SqlParameter("ok", SqlDbType.Bit );
                        okParameter.Direction = ParameterDirection.Output;
                        cmd.Parameters.Add(okParameter);

                        await con.OpenAsync();
                        await cmd.ExecuteScalarAsync();
                        await con.CloseAsync();

                        //DataSet ds = new DataSet();
                        //con.Open();
                        //da.Fill(ds, "PostFormDataResult");
                        //con.Close();
                        //ds.DataSetName = "FormData";
                        //ds.DataSetName = "Data";

                        //ds2.Tables.Add(ds.Tables[0].Copy());

                        msg = "";
                        retries = 0;


                        string fresult = Helpers.FormatJson(resultParameter.Value.ToString());
                        return Ok(fresult);

                        //return ds2;
                    }
                }
                catch (Exception ex)
                {
                    msg = ex.Message;
                }
                retries--;
                System.Threading.Thread.Sleep(50);
            }

            if (msg == "") msg = "Time out";
            return BadRequest(msg);
            //return ResultDataSet("Result", "FAIL", msg);
        }

        //private DataSet ResultDataSet(string datatablename, string resultcode = "OK", string message = "")
        //{
        //    DataSet ds = new DataSet();
        //    DataTable dt = new DataTable();
        //    dt.Columns.Add("Code");
        //    dt.Columns.Add("Message");
        //    ds.Tables.Add(dt);
        //    DataRow r = dt.NewRow();
        //    r["Code"] = resultcode;
        //    r["Message"] = message;
        //    dt.Rows.Add(r);
        //    dt.TableName = datatablename;
        //    return ds;
        //}
    }
}
