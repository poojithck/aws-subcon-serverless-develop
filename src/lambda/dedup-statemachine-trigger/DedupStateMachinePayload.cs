using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace dedup_statemachine_trigger;

public class DedupStateMachinePayload
{
    public string Bucketname { get; set; }  
    public string Prefix { get; set; }
    public string ReceiptHandle { get; set; }
    public string DelayTimeStamp { get; set; }
}