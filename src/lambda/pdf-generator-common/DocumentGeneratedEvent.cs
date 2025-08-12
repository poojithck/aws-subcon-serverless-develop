using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace pdf_generator_common
{
    public class DocumentGeneratedEvent
    {
        public string RequestId { get; set; }
        public string FileType { get; set; }
        [JsonExtensionData]
        public Dictionary<string, JToken> ExtraFields { get; set; } = new();
        public DocumentGeneratedEvent()
        {

        }
        public DocumentGeneratedEvent(string RequestId, string FileType, Dictionary<string, JToken> ExtraFields)
        {
            this.RequestId = RequestId;
            this.FileType = FileType;
            this.ExtraFields = ExtraFields;
        }
    }

}
