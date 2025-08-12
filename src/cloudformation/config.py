import os
from troposphere import (Ref)


# Env Variables
jenkins_build_number = os.environ.get('BUILD_NUMBER', 'BUILD_NUMBER')
branch_name = os.environ.get('BRANCH_NAME', 'develop')
LAMBDA_CODE_LOCATION = os.environ.get(
    'LAMBDA_CODE_S3_URL', 'LAMBDA_CODE_S3_URL')
S3_BUCKET = os.environ.get('S3_BUCKET', 'S3_BUCKET')
S3_BUILD_KEYPATH = os.environ.get('S3_BUILD_KEYPATH', 'S3_BUILD_KEYPATH')

LAMBDA_CODE_THUMBNAILS_ZIP = os.environ.get('LAMBDA_CODE_THUMBNAILS_ZIP', 'LAMBDA_CODE_THUMBNAILS_ZIP')
LAMBDA_CODE_DEDUP_TRIGGER_ZIP = os.environ.get('LAMBDA_CODE_DEDUP_TRIGGER_ZIP', 'LAMBDA_CODE_DEDUP_TRIGGER_ZIP')
LAMBDA_CODE_DEDUP_S3_ZIP = os.environ.get('LAMBDA_CODE_S3_DEDUP_ZIP', 'LAMBDA_CODE_S3_DEDUP_ZIP')
LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP = os.environ.get('LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP', 'LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP')
LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP = os.environ.get('LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP', 'LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP')
LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP = os.environ.get('LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP', 'LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP')
LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP = os.environ.get('LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP', 'LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP')
LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP = os.environ.get('LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP', 'LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP')
LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP = os.environ.get('LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP', 'LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP')
LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP = os.environ.get('LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP', 'LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP')

DYNAMO_DB_TABLE_NAME_SCP_TO_SNOW = "SCPToSnowMediaUploadRequest"

if not branch_name:
    raise Exception("Need a branch name set to confiure environment")

branch_name = branch_name.lower()

if not jenkins_build_number:
    raise Exception("Need a jenkins build number as environment variable")

if not LAMBDA_CODE_LOCATION:
    raise Exception("Need a S3 location for lambda code for this build")

env_prefix = os.environ.get('CFN_ENV', 'dev').lower()
stack_name = f"subcon-serverless1-{env_prefix.upper()}"
scp_stack_name = f"SubConPortal-{env_prefix.upper()}"

account_ids = {
    'dev': '638325003329',
    'test': '638325003329',
    'uat': '708477449728',
    'prod': '708477449728'
}
unmaccount_ids = {
    'dev': '613216603311',
    'test': '633920038577',
    'uat': '930785722490',
    'prod': '463834370498'
}

account_id = account_ids[env_prefix]
unmaccount_id = unmaccount_ids[env_prefix]
ref_account_id = Ref('AWS::AccountId')
region = 'ap-southeast-2'

# Parameters
ref_stack_id = Ref('AWS::StackId')
ref_region = Ref('AWS::Region')
ref_stack_name = Ref('AWS::StackName')

app_name = 'subcon-serverless'
pdf_generator_app_name = 'DocumentGenerator'
lambda_runtime = "dotnet6"
s3_bucket_name = f"ss.subconportal-{env_prefix}"
s3_bucket_omma_artefacts = f"ss.artefacts-store-{env_prefix}"
s3_bucket_artifact_deletion = f"ss.delete-snow-artifact-{env_prefix}"
tag_bus_unit = "FC"
tag_division = "Telco"
default_eventbus_name = "default"

common_tags = {
    "APP-SERVICE": app_name,
    "BUS-UNIT": tag_bus_unit,
    "DIVISION": tag_division,
    "ENV": env_prefix.upper()
}

pdf_generator_common_tags = {
    "APP-SERVICE": pdf_generator_app_name,
    "BUS-UNIT": tag_bus_unit,
    "DIVISION": tag_division,
    "ENV": env_prefix.upper()
}

EMAIL_SUBSCRIPTIONS = [
    'raj.bonigala@servicestream.com.au'
]



usagePlanParams = {
    'QuotaLimit': 50000,
    'QuotaPeriod': 'MONTH',
    'ThrottleBurstLimit': 500,
    'ThrottleRateLimit': 5000
}


ssm_config_key = f"{stack_name}-{env_prefix}"

apiStages = [env_prefix]

# esb_ip_ranges = {
#     'dev': ["10.101.161.0/26", "10.101.161.64/26", "10.101.161.128/26"],
#     'test': ["10.101.165.0/26", "10.101.165.64/26", "10.101.165.128/26"],
#     'uat': ["10.101.169.0/26", "10.101.169.64/26", "10.101.169.128/26"],
#     'prod': ["10.101.173.0/26", "10.101.173.64/26", "10.101.173.128/26"]    
# }


ss_ip_ranges = {
    'ss_lan_1': '10.3.133.0/24',
    'ss_wifi_1': '10.3.150.0/24',
}

queues_config = {
    'SnowArtifactFileSysId': {
        'name': 'ServiceNow-Artifact-List',
        'dlq_max_receive_count': 5
    },
    'SnowArtifactFileSysId2': {
        'name': 'ServiceNow-Artifact-List2',
        'dlq_max_receive_count': 5
    },
    'SCPArtifactUpload': {
        'name': 'SCP-ServiceNow-Artifacts-Upload',
        'dlq_max_receive_count': 5
    },
    'DeduplicationQueue': {
        'name': 'Media-Deduplication-Queue',
        'dlq_max_receive_count': 5
    }
}

def queue_config_for(env_name, logical_name, queue_config):
    queue_name = f"{queue_config['name']}-{env_name.upper()}"
    return {
        'logical_name': logical_name,
        'name': queue_name,
        'fifo': queue_config.get('fifo', False),
        'dead_letter_queue': {
            'name': f"{queue_name}-DLQ",
            'max_receive_count': queue_config['dlq_max_receive_count']
        }
    }

def queues_for(env_name):
    return [queue_config_for(env_name, cfg, queues_config[cfg]) for cfg in queues_config]

env_specific_configs = {
    "SERVICENOW-ARTIFACT-PURGE-CODEBUILD-LOCATION": {
        "dev": f"source.aws.ss{env_prefix}.telco/unm-servicenow-artifact-purge-code/",
        "test": f"source.aws.ss{env_prefix}.telco/unm-servicenow-artifact-purge-code/",
        "uat": f"source.aws.ss{env_prefix}.telco/unm-servicenow-artifact-purge-code/",
        "prod": f"source.aws.ss{env_prefix}.telco/unm-servicenow-artifact-purge-code/"
    }
}
