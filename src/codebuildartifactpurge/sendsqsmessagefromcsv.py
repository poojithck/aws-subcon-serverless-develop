import boto3
import base64
from botocore.exceptions import ClientError
import json
import psycopg2
import sys
from os import environ
import csv
from datetime import datetime
import smtplib
from email.mime.text import MIMEText
import gzip
import concurrent.futures

clientssm = boto3.client('ssm')
config_response = clientssm.get_parameter(Name="/servicestream/ServiceNowArtifacts/CodeBuild/Job/config/dev")
ssm_response_value = config_response['Parameter']['Value']
ssm_response_json = json.loads(ssm_response_value)
sqsurl = ssm_response_json['sqsurl']
#print the sqsurl
print(f"sqsurl: {sqsurl}")

def job_exec():

    # Get User's input via environment variable.
    
    
    current_datetime_subject = datetime.now().strftime("%Y-%m-%d %H-%M-%S")
    


    try:
        #code to read csv files from s3 bucket
        
        s3 = boto3.client('s3')

        #read the env variable env
        env = environ.get('env')

        #print the environment
        print(f"Environment: {env}")

        #read ssm config purgejob from SSM
        
        num_parts = 8

        #read bucketname from ssmresponse json
        
        bucketname = ssm_response_json['bucketname']
        #print the bucketname
        print(f"Bucketname: {bucketname}")
        #read path from ssmresponse
        objectpath = ssm_response_json['objectpath']
        #print the path
        print(f"objectpath: {objectpath}")

        #check if numparts is present ssm response if yes read the value
        if 'numparts' in ssm_response_json:
            num_parts = ssm_response_json['numparts']
            #print the numparts
        
        print(f"numparts: {num_parts}")

        #read the sqs url from ssm
        
        



        bucket = bucketname
        key = objectpath
        #key = environ.get('filetoprocess')
        #num_parts = environ.get('fileparts')

        #check if num_parts is not null
        # if num_parts is not None:
        #     #convert num_parts to number
        #     num_parts = int(num_parts)

        response = s3.get_object(Bucket=bucket, Key=key)

        #print the bucket and key
        print(f"Processing Bucket: {bucket}, Key: {key}")
        #retrieve the just the file and extn from key
        keyparts = key.split('/')
        actualfilename = keyparts[len(keyparts)-1]
        #print the actualfilename
        print(f"Actual filename: {actualfilename}")
        csv_file = response['Body']

        #move and not copy the file to another location
        copy_source = {'Bucket': bucket, 'Key': key}

        #remove spaces from current_datetime_subject
        inprogresstime = current_datetime_subject.replace(" ", "")
        inprogressfilename = f"inprogress/{inprogresstime}-ts-{actualfilename}"
        s3.copy_object(Bucket=bucket, Key=inprogressfilename, CopySource=copy_source)
        print(f"Moved the file to inprogress: {actualfilename}")
        #delete the original file
        s3.delete_object(Bucket=bucket, Key=key)
        print(f"Deleted the original file: {actualfilename}")
        



        csv_lines = response['Body'].read().decode('utf-8').splitlines()
        part_size = len(csv_lines) // num_parts
        csv_parts = [csv_lines[i:i + part_size] for i in range(0, len(csv_lines), part_size)]

        with concurrent.futures.ThreadPoolExecutor(max_workers=num_parts) as executor:
            futures = []
            for part in csv_parts:
                futures.extend(executor.submit(process_line, line) for line in part)

            # Wait for all futures to complete
            for future in concurrent.futures.as_completed(futures):
                try:
                    future.result()
                except Exception as e:
                    print(f"An error occurred: {e}")
        
        #move the file from inprogress folder to completed folder
        copy_source_inprogress = {'Bucket': bucket, 'Key': inprogressfilename}
        completedtime = current_datetime_subject
        s3.copy_object(Bucket=bucket, Key=f"completed/{actualfilename}-ts-{completedtime}", CopySource=copy_source_inprogress)
        print(f"Moved the file to completed: {actualfilename}")

        #delete the inprogress file
        s3.delete_object(Bucket=bucket, Key=inprogressfilename)
        print(f"Deleted the inprogress file: {inprogressfilename}")

        # csvreader = csv.reader(csv_file.read().decode('utf-8').splitlines())


        # #reader = csv.DictReader(csv_string.splitlines(), delimiter=',')
        # for row in csvreader:

        #     #print the row
        #     print(row)

        #     #send field 10 as sqs body
        #     sqs_body = row[9]
        #     #send field 1 as sqs message attribute
        #     sqs_message_attribute = row[9]
        #     #send message to the sqs url
        #     sqs = boto3.client('sqs')
        #     queue_url = 'https://sqs.ap-southeast-2.amazonaws.com/638325003329/ServiceNow-Artifact-List-DEV'
        #     response = sqs.send_message(
        #         QueueUrl=queue_url,
        #         MessageAttributes={
        #             'AttributeOne': {
        #                 'DataType': 'String',
        #                 'StringValue': sqs_message_attribute
        #             }
        #         },
        #         MessageBody=(
        #             sqs_body
        #         )
        #     )
        #     #check for the response code and print success
        #     if response['ResponseMetadata']['HTTPStatusCode'] == 200:
        #         #also print the sqs body that was successfully sent in one line

        #         print(f"Message sent successfully! {sqs_body}")
        #     else:
        #         print(f"Message sent failure! {sqs_body}")
    except Exception as e:
        print(e)
        print('Error getting object {} from bucket {}. Make sure they exist '
              'and your bucket is in the same region as this '
              'function.'.format(key, bucket))
        raise e

def send_message(data):
    sqs = boto3.client('sqs')
    #queue_url = 'https://sqs.ap-southeast-2.amazonaws.com/638325003329/ServiceNow-Artifact-List-DEV'
    queue_url = sqsurl

    #send the message and await the response

    response = sqs.send_message(QueueUrl=queue_url, MessageBody=data)
    print(f"Message sent: {data}, MessageId: {response['MessageId']}")

def process_line(line):
    print(f"Processing line: {line}")
    
    messagebody=line.split(',')[0]
    #strip the double quotations before sending
    messagebody = messagebody.strip('"')
    send_message(messagebody)

job_exec()
