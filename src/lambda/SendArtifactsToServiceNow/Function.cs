using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Data;
using System.Text;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace SendArtifactsToServiceNow;

public class Function
{

    static string connString = "";
    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {
        connString = Environment.GetEnvironmentVariable("ConnectionString") ?? throw new ArgumentNullException(nameof(connString), "Connection string is null");
    }


    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an SQS event object and can be used 
    /// to respond to SQS messages.
    /// </summary>
    /// <param name="evnt"></param>
    /// <param name="context"></param>
    /// <returns></returns>
    public async Task FunctionHandler(SQSEvent evnt, ILambdaContext context)
    {
        foreach(var message in evnt.Records)
        {
            await ProcessMessageAsync(message, context);
        }
    }

    private async Task ProcessMessageAsync(SQSEvent.SQSMessage message, ILambdaContext context)
    {
        context.Logger.LogInformation($"Processed message {message.Body}");

        //List<string> testfileList = new List<string>();
        //testfileList.Add("filename1");
        //testfileList.Add("filename2");

        //await SendMessageToEsb("testpwo", "testwo", "testtaskid", testfileList, testfileList );

        //Declare a postgres connection string
        //string connString = Environment.GetEnvironmentVariable("ConnectionString");

        //check the connection string if null
        if (connString == null)
        {
            context.Logger.LogInformation("connString is null");
            return;
        }

        //create a new connection
        await using var conn = new NpgsqlConnection(connString);

        //read the json message from message.Body which has a property called artefact_id
        var incomingMessage = JsonConvert.DeserializeObject<Dictionary<string, string>>(message.Body);

        //check if incomingmessage is null
        if (incomingMessage == null)
        {
            context.Logger.LogInformation("incomingMessage is null");
            return;
        }

        incomingMessage.TryGetValue("external_workorder_id", out string? wo_id_text);


        context.Logger.LogInformation("inbound external work order:" + wo_id_text);

        //check if task_id_txt is null
        if (wo_id_text == null)
        {
            context.Logger.LogInformation("work id is null");
            return;
        }

        string sql = "select wo.external_parent_work_order_id,wo.external_work_order_id, t.external_task_id, t.task_id  from task t join work_order wo on t.work_order_id = wo.work_order_id " +
            "where wo.external_work_order_id = @workorder_external_id";

        //create a collection to store external_parent_work_order_id, external_work_order_id, external_task_id, task_id


        string external_parent_wo = "";
        string external_wo = "";
        //create a list of workorders
        List<string> tasknameids = new List<string>();

        using (var cmd = new NpgsqlCommand())
        {
            //create a list of string to store filenames
            List<string> filenames = new List<string>();
            cmd.Connection = conn;

            if(conn.State != ConnectionState.Open)
                await conn.OpenAsync();

            cmd.CommandText = sql;

            cmd.Parameters.AddWithValue("workorder_external_id", wo_id_text);
            using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    //read the fields external_parent_work_order_id, external_work_order_id, external_task_id, task_id
                    var external_parent_work_order_id = reader.GetString(reader.GetOrdinal("external_parent_work_order_id"));
                    var external_work_order_id = reader.GetString(reader.GetOrdinal("external_work_order_id"));
                    var external_task_id = reader.GetString(reader.GetOrdinal("external_task_id"));
                    var task_id = reader.GetInt32(reader.GetOrdinal("task_id"));
                    external_parent_wo = external_parent_work_order_id;
                    external_wo = external_work_order_id;

                    //store these in the workorder object
                    tasknameids.Add(external_task_id +"," +task_id.ToString());

                    //Console log here 
                    context.Logger.LogInformation("external_parent_work_order_id:" + external_parent_work_order_id + ", external_work_order_id:" + external_work_order_id + ", external_task_id:" + external_task_id + ", task_id:" + task_id);
                }
            }
        }

        //loop through workorders and call CopyFiles
        foreach (var tasknameid in tasknameids)
        {
            //split the tasknameids by comma and store in an array
            string[] tasknameidarray = tasknameid.Split(',');

            //call CopyFiles
            await CopyFiles(context, conn, Int32.Parse(tasknameidarray[1]), external_parent_wo, external_wo, tasknameidarray[0]);
        }

        

        // TODO: Do interesting work based on the new message
        await Task.CompletedTask;
    }

    private static async Task CopyFiles(ILambdaContext context, NpgsqlConnection conn, int task_id, string external_parent_work_order_id, string external_work_order_id, string external_task_id)
    {
        //print s3_path field from the selected if there are results
        try
        {
            

            if (conn.State != ConnectionState.Open)
                await conn.OpenAsync();


            using (NpgsqlCommand cmd = conn.CreateCommand())
            {
                //create a list of string to store filenames
                List<string> filenames = new List<string>();
                List<string> fileextns = new List<string>();

                //read from the table called artefact by artefact_id
                string sql = "SELECT * FROM artefact WHERE task_id = @task_id and sent_to_nbn_claims is null and sent_to_servicenow is null";


                cmd.CommandText = sql;

                cmd.Parameters.AddWithValue("task_id", task_id);
                using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        // Use a StringBuilder to build the row string
                        StringBuilder rowString = new StringBuilder();

                        //read the field named s3_path
                        var s3_path = reader.GetString(reader.GetOrdinal("s3_path"));
                        var filename = reader.GetString(reader.GetOrdinal("filename"));
                        var artifactId = reader.GetInt32(reader.GetOrdinal("artefact_id"));
                        var filextn = reader.GetString(reader.GetOrdinal("content_type"));

                        //print the s3_path
                        context.Logger.LogInformation("s3_path:" + s3_path + ", filename:" + filename + ",fileextn:" + filextn + ", artifactId:" + artifactId);

                        //add the filename to the list
                        filenames.Add(filename);
                        fileextns.Add(filextn);

                        var s3_source_bucket = Environment.GetEnvironmentVariable("S3SourceBucket");
                        //remove s3://ss.subconportal-prod fromt s3_path to just get the remaining s3 path
                        var s3_path_wo_sourcebucket = s3_path.Replace("s3://" + s3_source_bucket + "/", "");

                        //print the s3_path_wo_sourcebucket
                        context.Logger.LogInformation("s3_path_wo_sourcebucket:" + s3_path_wo_sourcebucket);


                        //using the s3 object, copy this file to another s3 destination bucket
                        var s3_destination_bucket = Environment.GetEnvironmentVariable("S3DestinationBucket");
                        var s3_destination_path = s3_destination_bucket + "/" + s3_path_wo_sourcebucket;

                        context.Logger.LogInformation("s3_destination_path:" + s3_destination_path);

                        //create a new s3 client
                        var s3Client = new Amazon.S3.AmazonS3Client();

                        //copy to destination bucket
                        var copyResponse = await s3Client.CopyObjectAsync(s3_source_bucket, s3_path_wo_sourcebucket, s3_destination_bucket, s3_path_wo_sourcebucket);

                        if (copyResponse.HttpStatusCode == System.Net.HttpStatusCode.OK)
                        {
                            Console.WriteLine($"Object copied successfully to {s3_destination_bucket}/{s3_path_wo_sourcebucket}");

                            //update the fields sent_to_nbn_claims as true in table called artefact by artefact_id
                            //using NpgsqlCommand cmd_update = await UpdateSentToNBN(artifactId);
                            await UpdateSentToNBN(artifactId);
                            var conversationId = Guid.NewGuid().ToString();
                            await SaveRequestInDatabase(conversationId, external_parent_work_order_id, external_work_order_id, external_task_id, filename, filextn);
                        }
                        else
                        {
                            Console.WriteLine($"Error copying object: {s3_path} : {copyResponse.HttpStatusCode}");
                        }

                    }

                    

                    //call the below method only after the entire while loop is done
                    //await SaveRequestInDatabase(conversationId, external_parent_work_order_id, external_work_order_id, external_task_id, filenames, fileextns);

                    //await SendMessageToEsb(conversationId, external_parent_work_order_id, external_work_order_id, external_task_id, filenames, fileextns);
                }
            }

        }
        catch (Exception ex)
        {
            context.Logger.LogInformation(ex.Message);
        }
    }

    private static async Task SendMessageToEsb(string conversationId, string external_parent_work_order_id, string external_work_order_id, string external_task_id, List<string> filenames, List<string> fileextns)
    {
        // create a variable with name conversationId and generate a guid like d699f7b4-1b5c-3d10-486f-755cdc4bcbe8
        

        //create a json string with the following format
        //{"conversationId":"d699f7b4-1b5c-3d10-486f-755cdc4bcbe8","externalParentWorkOrder":"WO-0000000000001","externalWorkOrder":"WO-0000000000001","externalTask":"WO-0000000000001","filename":"test.pdf","contentType":""}

        //convert filenames list to a comma separated list
        var filenamesstring = string.Join(",", filenames);
        var fileextnstring = string.Join(",", fileextns);

        var json = "{\"conversationId\":\"" + conversationId + "\",\"parentWorkOrderId\":\"" + external_parent_work_order_id + "\",\"workOrderId\":\"" + external_work_order_id + "\",\"taskId\":\"" + external_task_id + "\",\"filename\":\"" + filenamesstring + "\",\"contentType\":\"" + fileextnstring + "\"}";

        //get the esburl from the environment variable esburl
        var esburl = Environment.GetEnvironmentVariable("esburl");
        var esbusername = Environment.GetEnvironmentVariable("esbusername");
        var esbpassword = Environment.GetEnvironmentVariable("esbuserpwd");

        //create a new http client
        var client = new HttpClient();

        //auth 
        //var byteArray = Encoding.ASCII.GetBytes(esbusername + ":" + esbpassword);

        //client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

        //send the json to the esburl
        var response = await client.PostAsync(esburl, new StringContent(json, Encoding.UTF8, "application/json"));

        //check the response and log
        if (response.IsSuccessStatusCode)
        {
            //log the response including all the incoming varaibles

            Console.WriteLine($"Message sent successfully to {esburl}");
            Console.WriteLine($"ESB Request Body Success: {json}");
        }
        else
        {
            Console.WriteLine($"Error sending message to {esburl} : {response.StatusCode}");
            Console.WriteLine($"ESB Request Body Failure: {json}");
        }
    }

    private static async Task SaveRequestInDatabase(string conversationId, string external_parent_work_order_id, string external_work_order_id, string external_task_id, string filename, string fileextn)
    {


        //get the dynamo db name from environment
        var dynamodbname = Environment.GetEnvironmentVariable("dynamodb_table_name");

        //create a new dynamodb client
        var client = new AmazonDynamoDBClient();

        //var filenamesstring = string.Join(",", filenames);
        //var fileextnstring = string.Join(",", fileextns);


        try
        {
            var json = "{\"conversationId\":\""
                + conversationId
                + "\",\"parentWorkOrderId\":\""
                + external_parent_work_order_id
                + "\",\"workOrderId\":\""
                + external_work_order_id
                + "\",\"taskId\":\""
                + external_task_id
                + "\",\"filename\":\""
                + filename
                + "\",\"contentType\":\""
                + fileextn
                + "\",\"noteId\":\""
                + "TERMINAL-STATE-UPLOAD"
                + "\",\"summary\":\""
                + ""
                + "\",\"notes\":\""
                + ""
                + "\",\"isSentToNBN\":\""
                + false
                + "\"}";

            string currentDateTimeTicks = DateTimeOffset.Now.ToUnixTimeMilliseconds().ToString();

            //create a new request object
            var request = new PutItemRequest
            {
                TableName = dynamodbname,
                Item = new Dictionary<string, AttributeValue>
            {
                { "conversationId", new AttributeValue { S = Guid.NewGuid().ToString() } },
                { "RequestDateTimeUtcTicks", new AttributeValue { S = currentDateTimeTicks } },
                { "RequestDateTime", new AttributeValue { S = DateTime.Now.ToString() } },
                { "parentWorkOrderId", new AttributeValue { S = external_parent_work_order_id } },
                { "workOrderId", new AttributeValue { S = external_work_order_id } },
                { "taskId", new AttributeValue { S = external_task_id } },
                { "filename", new AttributeValue { S = string.Join(",", filename) } },
                { "contentType", new AttributeValue { S = string.Join(",", fileextn) } },
                { "RequestBody", new AttributeValue { S = json } }
            }
            };

            //save the request in dynamodb
            var response = await client.PutItemAsync(request);

            //check the response and log
            if (response.HttpStatusCode == System.Net.HttpStatusCode.OK)
            {
                Console.WriteLine($"Request saved successfully to dynamodb: {dynamodbname}");
                Console.WriteLine($"DynamoDB Request Body Success: {request.Item}");
            }
            else
            {
                Console.WriteLine($"Error saving request to dynamodb: {dynamodbname} : {response.HttpStatusCode}");
                Console.WriteLine($"DynamoDB Request Body Failure: {json}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving request to dynamodb: {ex.Message}");
            throw;
        }

    }

    private static async Task<NpgsqlCommand> UpdateSentToNBN(int artifactId)
    {
        await using var conn = new NpgsqlConnection(connString);

        try
        {
            using (conn)
            {
                if (conn.State != ConnectionState.Open)
                {
                    await conn.OpenAsync();
                }

                string sql_update = "UPDATE artefact SET sent_to_nbn_claims = True WHERE artefact_id = @artefact_id";
                //convert artifactId to int
                var artefact_id = artifactId;
                NpgsqlCommand cmd_update = new NpgsqlCommand(sql_update, conn);
                cmd_update.Parameters.AddWithValue("ArtifactID", artifactId);
                await cmd_update.ExecuteNonQueryAsync();
                return cmd_update;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error Occurred:", ex.Message, ex.StackTrace);
            throw;
        }
    }


}