from config import *
from troposphere import (GetAtt, ImportValue, Sub, Tags)
from troposphere.awslambda import(Function, Code, Environment, VPCConfig, EventSourceMapping)
from troposphere.ec2 import (SecurityGroup)
from troposphere.s3 import (Bucket, NotificationConfiguration, LambdaConfigurations)
from resources.sqs_sqs import get_sqs_queues, queue_config_for
from troposphere.serverless import SQSEvent
from resources.aws_vpc import *



security_group = SecurityGroup(
    "LambdaSecurityGroup",
    GroupDescription="Security group for lambda functions",
    VpcId=vpc_id_imported,
    Tags=Tags(
        {
            **{"Name": f"{stack_name}-sg-{env_prefix}"},
            **common_tags
        }
    )
)

vpc_config = VPCConfig(
    SubnetIds=[private_subnet_a_imported, private_subnet_b_imported, private_subnet_c_imported],
    SecurityGroupIds=[Ref(security_group)]
)

lambda_scp_thumbnails = Function(
    "scpthumbnailslambda",
    FunctionName=f"{stack_name}-Thumbnails",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_THUMBNAILS_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for creating thumbnails for SCP',
    Handler='scp-image-thumbnails::scp_image_thumbnails.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_dedup_s3 = Function(
    "scpdedups3",
    FunctionName=f"{stack_name}-dedup-s3",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DEDUP_S3_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for deleting duplicate S3 objects based on ETag',
    Handler='scp-dedup-s3::scp_dedup_s3.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_dedup_statemachine_trigger = Function(
    "scpdedupStateMachineTrigger",
    FunctionName=f"{stack_name}-dedup-statemachine-trigger",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DEDUP_TRIGGER_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for to trigger deduplication state machine on sqs message receive',
    Handler='dedup-statemachine-trigger::dedup_statemachine_trigger.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id,
        "StateMachineArn": GetAtt("DeduplicationStateMachine", "Arn")
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

ingress_queues = get_sqs_queues([queue_config_for(env_prefix, 'DeleteSnowArtifactSysIdQueue', {
    'name': 'Snow-Artifacts-To-Be-Deleted',
    'fifo': False,
    'dlq_max_receive_count': 5,
    'dead_letter_queue': {
        'name' : 'Snow-Artifacts-To-Be-Deleted'
    }
})])

[ingress_dlq, snow_artifacts_for_delete_events_queue] = ingress_queues

lambda_delete_snow_artifact_input_file_splitter = Function(
    "deletesnowartifactfilesplitter",
    FunctionName=f"{stack_name}-delete-snow-artifact-file-splitter",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for splitting input file for deleting artifact from Service Now into smaller chunks',
    Handler='delete-servicenow-artifact-input-file-splitter::delete_servicenow_artifact_input_file_splitter.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id        
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_delete_snow_artifact_checker = Function(
    "deletesnowartifactchecker",
    FunctionName=f"{stack_name}-delete-snow-artifact-checker",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for checking if artifact already exists in s3 before deleting from Service Now',
    Handler='delete-servicenow-artifact-s3-checker::delete_servicenow_artifact_s3_checker.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id        
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_delete_snow_artifact_downloader = Function(
    "deletesnowartifactdownloader",
    FunctionName=f"{stack_name}-delete-snow-artifact-downloader",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function to create a backup if artifact does not exist in s3 before deleting from Service Now',
    Handler='delete-servicenow-artifact-downloader::delete_servicenow_artifact_downloader.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id        
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_delete_snow_artifact = Function(
    "deletesnowartifact",
    FunctionName=f"{stack_name}-delete-snow-artifact",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for deleting artifact from Service Now',
    Handler='delete-servicenow-artifact::delete_servicenow_artifact.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id        
    }),
    VpcConfig=vpc_config,    
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_delete_snow_artifact2 = Function(
    "deletesnowartifact2",
    FunctionName=f"{stack_name}-delete-snow-artifact2",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function # 2 for deleting artifact from Service Now',
    Handler='delete-servicenow-artifact::delete_servicenow_artifact.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id,
        "snowurl":"",
        "snowusername":"",
        "snowpassword":""
    }),
    VpcConfig=vpc_config,    
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_upload_scp_artifact_to_snow = Function(
    "uploadartifacttosnow",
    FunctionName=f"{stack_name}-upload-artifacts-to-servicenow",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function for uploading artifact from SCP to Service Now',
    Handler='SendArtifactsToServiceNow::SendArtifactsToServiceNow.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id,
        "ConnectionString":"",
        "S3SourceBucket": f"ss.subconportal-{env_prefix}",
        "S3DestinationBucket": f"ss.artefacts-store-{env_prefix}",
        "esbClientId": "",
        "esbClientSecret": "",
        "esburl": "",
        "dynamodb_table_name": f"{DYNAMO_DB_TABLE_NAME_SCP_TO_SNOW}-{env_prefix.upper()}",
    }),
    VpcConfig=vpc_config,    
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

lambda_pdf_generator_submit = Function(
    "pdfgeneratorsubmit",
    FunctionName=f"{stack_name}-pdf-generator-submit",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function to request a pdf file from the PDF generator',
    Handler='pdf-generator-submit::pdf_generator_submit.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{pdf_generator_app_name}-{env_prefix}"},
            **pdf_generator_common_tags
        }
    )
)

lambda_pdf_generator_download = Function(
    "pdfgeneratordownload",
    FunctionName=f"{stack_name}-pdf-generator-download",
    Code=(
        Code(
            S3Bucket=S3_BUCKET,
            S3Key=f"{S3_BUILD_KEYPATH}/{LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP}"
        )
    ),
    MemorySize=512,
    Timeout=900,
    Description='Lambda function to download the generated PDF from the PDF generator and move it to S3 Location',
    Handler='pdf-generator-download::pdf_generator_download.Function::FunctionHandler',
    Runtime=lambda_runtime,
    Role=GetAtt("scpLambdaExecutionRole1", "Arn"),
    Environment=Environment(Variables={
        "ENV": env_prefix,
        "ACCOUNT_ID": account_id
    }),
    VpcConfig=vpc_config,
    Tags=Tags(
        {
            **{"Name": f"{pdf_generator_app_name}-{env_prefix}"},
            **pdf_generator_common_tags
        }
    )
)

purge_servicenow_artifact = EventSourceMapping(
    "SnowArtifactFileSysIdEventSourceMapping",
    BatchSize=1,
    Enabled=True,
    EventSourceArn=GetAtt("SnowArtifactFileSysId", "Arn"),
    FunctionName=GetAtt("deletesnowartifact", "Arn")
)

purge_servicenow_artifact2 = EventSourceMapping(
    "SnowArtifactFileSysIdEventSourceMapping2",
    BatchSize=10,
    Enabled=True,
    EventSourceArn=GetAtt("SnowArtifactFileSysId2", "Arn"),
    FunctionName=GetAtt("deletesnowartifact2", "Arn")
)

sqs_trigger_upload_artifact_to_servicenow = EventSourceMapping(
    "SnowArtifactUploadEventSourceMapping",
    BatchSize=10,
    Enabled=True,
    EventSourceArn=GetAtt("SCPArtifactUpload", "Arn"),
    FunctionName=GetAtt("uploadartifacttosnow", "Arn")
)

sqs_trigger_deduplicate = EventSourceMapping(
    "StateMachineDeduplicationEventSourceMapping",
    BatchSize=1,
    Enabled=True,
    EventSourceArn=GetAtt("DeduplicationQueue", "Arn"),
    FunctionName=GetAtt(lambda_dedup_statemachine_trigger, "Arn")
)



lambda_resources = [security_group, lambda_scp_thumbnails, lambda_dedup_statemachine_trigger, lambda_dedup_s3,
                    lambda_delete_snow_artifact_input_file_splitter, lambda_delete_snow_artifact_checker,
                    lambda_delete_snow_artifact_downloader,
                    lambda_delete_snow_artifact, lambda_delete_snow_artifact2, purge_servicenow_artifact, purge_servicenow_artifact2,
                    lambda_upload_scp_artifact_to_snow, sqs_trigger_upload_artifact_to_servicenow,
                    sqs_trigger_deduplicate,                    
                    lambda_pdf_generator_submit, lambda_pdf_generator_download]