namespace delete_servicenow_artifact_common
{
    public class SystemConfiguration
    {
        public string SnowUrl { get; set; }
        public string SnowUsername { get; set; }
        public string SnowPassword { get; set; }
        public string InputBucketName { get; set; }
        public string ArtefactsBucketName { get; set; }
        public string DeletionQueueUrl { get; set; }
        public int RecordCount { get; set; }
    }

    public static class SSMValues
    {
        public static string SSMPath = $"/servicestream/ServiceNowArtifacts/Delete/Job/config/{Environment.GetEnvironmentVariable("ENV")}";
    }    
}
