using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace pdf_generator_common
{
    public class JObjectConverter : JsonConverter<JObject>
    {
        public override JObject ReadJson(JsonReader reader, Type objectType, JObject existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.String)
            {
                return JObject.Parse(reader.Value.ToString()); // Parse JSON string to JObject
            }
            else if (reader.TokenType == JsonToken.StartObject)
            {
                return JObject.Load(reader); // Read as JObject directly
            }

            throw new JsonSerializationException("Unexpected token when deserializing JObject.");
        }

        public override void WriteJson(JsonWriter writer, JObject value, JsonSerializer serializer)
        {
            value.WriteTo(writer);
        }
    }
}
