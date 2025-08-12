namespace pdf_generator_common
{
    public class PdfGeneratorSystemConfiguration
    {
        public string PdfGeneratorUrl{ get; set; }
        public string StoreBucketName { get; set; }
        public string ArtefactsBucketName { get; set; }
        public string PdfGeneratorApiKeyId { get; set; }
    }

    public static class SSMValues
    {
        public static string SSMPath = $"/servicestream/DocumentGenerator/SCPClient/config/{Environment.GetEnvironmentVariable("ENV") ?? "dev"}";
    }    
}
