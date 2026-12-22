using Newtonsoft.Json;

namespace formhandler.well_fair.nl
{
    public class Helpers
    {
 



        public static string FormatJson(string json)
        {

            dynamic parsedJson = JsonConvert.DeserializeObject(json);
            return JsonConvert.SerializeObject(parsedJson, Formatting.Indented);
        }
    }
}
