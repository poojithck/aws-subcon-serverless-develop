from troposphere.iam import Policy, Role
from troposphere.awslambda import (Permission)
from resources.aws_lambda import lambda_scp_thumbnails, lambda_delete_snow_artifact_input_file_splitter, lambda_delete_snow_artifact_checker, lambda_delete_snow_artifact_downloader, lambda_pdf_generator_download
from resources.eventbridge import downloader_lambda_event_bridge_rule, pdf_generator_download_lambda_event_bridge_rule
from troposphere import GetAtt, ImportValue, Sub
from config import *

pdfGenApiKeyExpName = f'DocumentGeneratorApiKey-{env_prefix}'
pdfGenApiKey = ImportValue(pdfGenApiKeyExpName)

lambda_execution_role = Role(
    "scpLambdaExecutionRole1",
    Path="/",
    ManagedPolicyArns=[
        "arn:aws:iam::aws:policy/service-role/AWSLambdaVPCAccessExecutionRole",
        "arn:aws:iam::aws:policy/AmazonSQSFullAccess",
        "arn:aws:iam::aws:policy/AmazonS3FullAccess",
        "arn:aws:iam::aws:policy/AmazonSSMReadOnlyAccess"
    ],
    Policies=[Policy(
        PolicyName="root",
        PolicyDocument={
            "Version": "2012-10-17",
            "Statement": [{
                "Action": [
                    "logs:*",                    
                    "s3:GetBucketNotification",
                    "s3:GetObjectTorrent",
                    "s3:GetMetricsConfiguration",
                    "s3:GetBucketWebsite",
                    "s3:GetEncryptionConfiguration",
                    "s3:GetObjectVersionAcl",
                    "s3:GetObjectVersionTorrent",
                    "s3:GetBucketPublicAccessBlock",
                    "s3:GetBucketVersioning",
                    "s3:GetObjectVersionForReplication",
                    "s3:ListMultipartUploadParts",
                    "s3:GetInventoryConfiguration",
                    "s3:GetObjectTagging",
                    "s3:GetObjectVersion",
                    "s3:ListBucketByTags",
                    "s3:ListBucketVersions",
                    "s3:DeleteObject",
                    "s3:GetBucketCORS",
                    "s3:ListBucketMultipartUploads",
                    "s3:Put*",
                    "s3:GetObject",
                    "s3:GetObjectVersionTagging",
                    "s3:GetBucketRequestPayment",
                    "s3:GetBucketAcl",
                    "s3:GetBucketTagging",
                    "s3:GetBucketLocation",
                    "s3:GetBucketPolicyStatus",
                    "s3:GetAccelerateConfiguration",
                    "s3:GetObjectAcl",
                    "s3:GetAnalyticsConfiguration",
                    "s3:GetBucketLogging",
                    "s3:GetReplicationConfiguration",
                    "s3:GetBucketPolicy",
                    "ssm:GetParameter",
                    "dynamodb:GetItem",
                    "dynamodb:PutItem",
                    "dynamodb:UpdateItem",
                    "dynamodb:DeleteItem",
                    "dynamodb:DescribeTable",
                    "dynamodb:Scan",
                    "dynamodb:DescribeStream",
                    "dynamodb:GetRecords",
                    "dynamodb:GetShardIterator",
                    "dynamodb:DescribeTimeToLive",
                    "dynamodb:BatchWriteItem",
                    "dynamodb:Query",
                    "events:PutEvents",
                    "states:StartExecution",
                    "states:DescribeExecution",
                    "apigateway:GET"
                ],
                "Resource": [
                    "arn:aws:logs:*:*:*",
                    f"arn:aws:ssm:*:*:parameter/servicestream/*",
                    f"arn:aws:s3:::{s3_bucket_name}",
                    f"arn:aws:s3:::{s3_bucket_name}/*",
                    f"arn:aws:s3:::{s3_bucket_omma_artefacts}",
                    f"arn:aws:s3:::{s3_bucket_omma_artefacts}/*",
                    f"arn:aws:s3:::{s3_bucket_artifact_deletion}",
                    f"arn:aws:s3:::{s3_bucket_artifact_deletion}/*",
                    f"arn:aws:s3:::{s3_bucket_omma_artefacts}-raj",
                    f"arn:aws:s3:::{s3_bucket_omma_artefacts}-raj/*",
                    f"arn:aws:dynamodb:*:*:table/{DYNAMO_DB_TABLE_NAME_SCP_TO_SNOW}*",
                    f"arn:aws:events:ap-southeast-2:{account_id}:event-bus/{default_eventbus_name}",
                    ImportValue(f'DocumentGeneratorEventBusArn-{env_prefix}'),
                    f"arn:aws:events:ap-southeast-2:{account_id}:event-bus/{default_eventbus_name}",
                    f"arn:aws:states:ap-southeast-2:{account_id}:stateMachine:{stack_name}-DeduplicationStateMachine",
                    Sub("arn:aws:apigateway:ap-southeast-2::/apikeys/${pdfGenApiKey}", pdfGenApiKey=pdfGenApiKey),
                ],
                "Effect": "Allow"
            }]
        })],
    AssumeRolePolicyDocument={
        "Version": "2012-10-17",
        "Statement": [{
            "Action": ["sts:AssumeRole"],
            "Effect": "Allow",
            "Principal": {
                "Service": ["lambda.amazonaws.com"]
            }
        }]
    },
)

media_artefacts_role = Role(
    "MediaUNMAccountsRole",
    Policies=[Policy(
        PolicyName="MediaUNMAccountsAssumeRolePolicy",
        PolicyDocument = {
    "Version": "2012-10-17",
    "Statement": [
        {
            "Sid": "GetAndPutObject",
            "Effect": "Allow",
            "Action": [
                "s3:GetObject",
                "s3:PutObject",
                "s3:ListBucket"
            ],
            "Resource": [
                f"arn:aws:s3:::{s3_bucket_name}",
                f"arn:aws:s3:::{s3_bucket_name}/*",
                f"arn:aws:s3:::{s3_bucket_omma_artefacts}",
                f"arn:aws:s3:::{s3_bucket_omma_artefacts}/*"
            ]
        }
    ]
})],
    AssumeRolePolicyDocument={
    "Version": "2012-10-17",
    "Statement": [
        {
            "Effect": "Allow",
            "Principal": {
                "AWS": f"arn:aws:iam::{unmaccount_id}:root"
            },
            "Action": "sts:AssumeRole",
            "Condition": {}
        }
    ]
},
)
# permission_invoke_lambda = Permission(
#     "lambdapermissioninvokefunc",
#     FunctionName=Ref(lambda_scp_thumbnails),
#     Action="lambda:InvokeFunction",
#     SourceArn=f"arn:aws:s3:::ss.artefacts-store-dev",
#     Principal="s3.amazonaws.com",
# )

splitter_lambda_permission =  Permission(
    "S3InvokeSplitterLambdaPermission",
    Action="lambda:InvokeFunction",
    FunctionName=Ref(lambda_delete_snow_artifact_input_file_splitter),  
    Principal="s3.amazonaws.com",  
    SourceArn=f"arn:aws:s3:::{s3_bucket_artifact_deletion}"
)

checker_lambda_permission =  Permission(
    "S3InvokeCheckerLambdaPermission",
    Action="lambda:InvokeFunction",
    FunctionName=Ref(lambda_delete_snow_artifact_checker),
    Principal="s3.amazonaws.com",  
    SourceArn=f"arn:aws:s3:::{s3_bucket_artifact_deletion}"
)

downloader_lambda_permission =  Permission(
    "S3InvokeDownloaderLambdaPermission",
    Action="lambda:InvokeFunction",
    FunctionName=Ref(lambda_delete_snow_artifact_downloader),
    Principal="events.amazonaws.com",  
    SourceArn=GetAtt(downloader_lambda_event_bridge_rule, "Arn")
)

pdf_generator_download_lambda_permission =  Permission(
    "EventBridgeInvokePDFDownloadLambdaPermission",
    Action="lambda:InvokeFunction",
    FunctionName=Ref(lambda_pdf_generator_download),
    Principal="events.amazonaws.com",  
    SourceArn=GetAtt(pdf_generator_download_lambda_event_bridge_rule, "Arn")
)



lambda_iam_resources = [lambda_execution_role, media_artefacts_role, splitter_lambda_permission, checker_lambda_permission, downloader_lambda_permission, pdf_generator_download_lambda_permission]