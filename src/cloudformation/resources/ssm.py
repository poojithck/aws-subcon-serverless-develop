from troposphere.ssm import Parameter as SSMParameter


from config import *
from troposphere import ImportValue, Sub

# SSM Parameter for RDS and SQS
ssm_config_path = f"/servicestream/ServiceNowArtifacts/CodeBuild/Job/config/{env_prefix}"
ssm_parameter = SSMParameter(
    "SSMParameterCodeBuildConfig",
    Name=ssm_config_path,
    Type="String",
    Value="-"
)

ssm_config_artifact_upload_path = f"/servicestream/ServiceNowArtifacts/Upload/Job/config/{env_prefix}"
ssm_parameter_snow_artifact_upload = SSMParameter(
    "SSMParameterServiceNowUploadConfig",
    Name=ssm_config_artifact_upload_path,
    Type="String",
    Value="-"
)

ssm_config_artifact_delete_path = f"/servicestream/ServiceNowArtifacts/Delete/Job/config/{env_prefix}"
ssm_parameter_snow_artifact_delete = SSMParameter(
    "SSMParameterServiceNowDeleteConfig",
    Name=ssm_config_artifact_delete_path,
    Type="String",
    Value=f"""{{
        "SnowUrl": "",
        "SnowUsername": "",
        "SnowPassword": "",
        "InputBucketName": "{s3_bucket_artifact_deletion}",
        "ArtefactsBucketName": "{s3_bucket_omma_artefacts}",
        "DeletionQueueUrl": "https://sqs.ap-southeast-2.amazonaws.com/{account_id}/{queues_config['SnowArtifactFileSysId']['name']}-{env_prefix.upper()}",
        "RecordCount": "20000"
    }}"""
)

pdfGenUrlExpName = f'DocumentGeneratorApiGatewayEndpoint-{env_prefix}'
pdfGenApiKeyExpName = f'DocumentGeneratorApiKey-{env_prefix}'
pdfGenUrl = ImportValue(pdfGenUrlExpName)
pdfGenApiKey = ImportValue(pdfGenApiKeyExpName)
ssm_parameter_pdf_generator_value = Sub('{"PdfGeneratorUrl": "${pdfGenUrl}", "PdfGeneratorApiKeyId": "${pdfGenApiKey}", "StoreBucketName": "${s3_bucket_name}", "ArtefactsBucketName": "${s3_bucket_omma_artefacts}"}', pdfGenUrl=pdfGenUrl, pdfGenApiKey=pdfGenApiKey, s3_bucket_name=s3_bucket_name, s3_bucket_omma_artefacts=s3_bucket_omma_artefacts)

ssm_parameter_pdf_generator = SSMParameter(
    "SSMParameterPdfGeneratorConfig",
    Name=f"/servicestream/DocumentGenerator/SCPClient/config/{env_prefix}",
    Type="String",
    Value=ssm_parameter_pdf_generator_value
)

ssm_resources = [ssm_parameter, ssm_parameter_snow_artifact_upload, ssm_parameter_snow_artifact_delete, ssm_parameter_pdf_generator]
