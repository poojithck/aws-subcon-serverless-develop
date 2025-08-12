from troposphere import Tags, GetAtt
from config import *
from resources.aws_lambda import lambda_delete_snow_artifact_input_file_splitter, lambda_delete_snow_artifact_checker
from resources.lambda_iam import checker_lambda_permission, splitter_lambda_permission
from troposphere.s3 import Bucket, Private, NotificationConfiguration, LambdaConfigurations, S3Key, Rules, Filter

bucket = Bucket(
    "SnowArtifactDeleteS3Bucket",
    BucketName=s3_bucket_artifact_deletion,
    AccessControl=Private,
    DependsOn=[lambda_delete_snow_artifact_input_file_splitter, lambda_delete_snow_artifact_checker, checker_lambda_permission, splitter_lambda_permission],
    NotificationConfiguration=NotificationConfiguration(
        LambdaConfigurations=[
            LambdaConfigurations(
                Event="s3:ObjectCreated:Put",  # Trigger for S3 PUT action
                Function=GetAtt(lambda_delete_snow_artifact_input_file_splitter, "Arn"),
                Filter=Filter(
                    S3Key=S3Key(
                        Rules=[
                            Rules(Name="suffix", Value=".csv"),  # Only .csv files
                            Rules(Name="prefix", Value="Upload/")  # Only in /Upload folder
                        ]
                    )
                )
            ),
            LambdaConfigurations(
                Event="s3:ObjectCreated:Put",  # Trigger for S3 PUT action
                Function=GetAtt(lambda_delete_snow_artifact_checker, "Arn"), 
                Filter=Filter(
                    S3Key=S3Key(
                        Rules=[
                            Rules(Name="suffix", Value=".csv"),  # Only .csv files
                            Rules(Name="prefix", Value="Processing/")  # Only in /Processing folder
                        ]
                    )
                )
            )
        ]
    ),
    Tags=Tags(
        {
            **{"Name": f"{app_name}-{env_prefix}"},
            **common_tags
        }
    )
)

s3_resources = [bucket]
