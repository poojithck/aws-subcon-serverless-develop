using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace delete_servicenow_artifact_common
{
    public class EventBridgeConfiguration
    {
    }
    
    public class TriggerDownloadArtefactEvent
    {
        public TriggerDownloadArtefactEvent(string artefactId, string s3Key)
        {
            ArtefactId = artefactId;
            S3Key = s3Key;
        }
        public string ArtefactId { get; set; }
        public string S3Key { get; set; }
    }
    public static class EventBridgeValues
    {
        public static string DownloadEventDetailType = "downloadArtefact";
        public static string DownloadEventSource = $"delete-servicenow-artifact-functions-{Environment.GetEnvironmentVariable("ENV")}";
    }
}
