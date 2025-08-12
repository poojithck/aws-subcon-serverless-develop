using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace pdf_generator_common
{
    public class GenerateDocumentResponse
    {
        public string RequestId { get; set; }
        [JsonExtensionData]
        public Dictionary<string, JToken> ExtraFields { get; set; }
    }
}
