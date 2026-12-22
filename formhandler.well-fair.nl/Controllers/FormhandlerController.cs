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
                    // The token must not leave the server: drop it from every result row.
                    var rows = Newtonsoft.Json.Linq.JToken.Parse(string.IsNullOrWhiteSpace(stringresult) ? "[]" : stringresult);
                    IEnumerable<Newtonsoft.Json.Linq.JToken> list = rows is Newtonsoft.Json.Linq.JArray a ? a : new[] { rows };
                    foreach (var row in list)
                    {
                        if (row is Newtonsoft.Json.Linq.JObject o)
                            o.Property("Token", StringComparison.OrdinalIgnoreCase)?.Remove();
                    }
                    return Ok(rows.ToString(Newtonsoft.Json.Formatting.Indented));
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

            // Only opening the connection is retried: until then nothing has been stored.
            // The stored procedure runs at most once, so a form is never saved twice.
            using SqlConnection con = new SqlConnection(_connectionString);
            const int attempts = 5;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    await con.OpenAsync();
                    break;
                }
                catch (Exception ex)
                {
                    if (attempt >= attempts) return BadRequest(ex.Message);
                    await Task.Delay(50 * attempt);
                }
            }

            string? result;
            try
            {
                using SqlCommand cmd = new SqlCommand("spSubmitFormDataV2", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("name", formname);
                cmd.Parameters.AddWithValue("data", data.ToString());
                cmd.Parameters.AddWithValue("token", token);

                SqlParameter resultParameter = new SqlParameter("result", SqlDbType.NVarChar, -1);
                resultParameter.Direction = ParameterDirection.Output;
                cmd.Parameters.Add(resultParameter);

                SqlParameter okParameter = new SqlParameter("ok", SqlDbType.Bit);
                okParameter.Direction = ParameterDirection.Output;
                cmd.Parameters.Add(okParameter);

                await cmd.ExecuteNonQueryAsync();
                result = resultParameter.Value as string;
            }
            catch (Exception ex)
            {
                // Not retried: the procedure may already have stored the form.
                return BadRequest(ex.Message);
            }

            // Formatting happens after storing; if the result is not valid JSON, return it as is.
            try
            {
                return Ok(Helpers.FormatJson(result ?? ""));
            }
            catch (JsonException)
            {
                return Ok(result);
            }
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
