using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace pdf_generator_common;
public class GeneratePdfRequest
{
    public string TemplateId { get; set; }

    [JsonConverter(typeof(JObjectConverter))]
    public JObject Payload { get; set; }
    public string RequestId { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JToken> ExtraFields { get; set; }
    //TODO: need to have clientdetails here
    public GeneratePdfRequest()
    {
        
    }
    public GeneratePdfRequest(string templateId, JObject payload, string requestId, Dictionary<string, JToken> extraFields)
    {
        TemplateId = templateId;
        Payload = payload;
        RequestId = requestId;
        ExtraFields = extraFields;
    }
};
