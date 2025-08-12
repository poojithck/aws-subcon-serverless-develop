from troposphere import Parameter, Ref, AWSObject, AWSProperty, codebuild, iam, logs, ImportValue,Sub
from troposphere.codebuild import Artifacts
from config import *
from resources.codebuildiam import *
from troposphere.ec2 import (SecurityGroup)

project_name_param_name = f"ServenowArtifactPurgeCodeBuildProject{env_prefix}"

# Define parameters (if needed)
project_name_param = Parameter(
    project_name_param_name,
    Description="Name of the CodeBuild project",
    Type="String"
)

security_group_codebuild = SecurityGroup(
    "CodeBuildSnowArtifactPurgeSecurityGroup",
    GroupDescription="Security group for Code Build",
    VpcId=vpc_id_imported,
    Tags=Tags(
        {
            **{"Name": f"{stack_name}-sg-{env_prefix}"},
            **common_tags
        }
    )
)

# Attach the required policy to the CodeBuild role

# Create the IAM role for CodeBuild

# Create the CloudWatch Logs group
logs_group = logs.LogGroup(
    "CodeBuildLogsGroup",
    LogGroupName=f"{stack_name}/aws/codebuild"
)

# Define the source settings
source = codebuild.Source(
    Type="S3",
    Location=env_specific_configs['SERVICENOW-ARTIFACT-PURGE-CODEBUILD-LOCATION'][env_prefix]
)

# Define the VPC configuration
vpc_config = codebuild.VpcConfig(
    VpcId=vpc_id_imported,
    Subnets=[private_subnet_a_imported, private_subnet_b_imported],
    SecurityGroupIds=[Ref(security_group_codebuild)]
)

# Define the build environment
environment = codebuild.Environment(
    ComputeType="BUILD_GENERAL1_MEDIUM",
    Image="aws/codebuild/amazonlinux2-x86_64-standard:4.0",
    Type="LINUX_CONTAINER",
    EnvironmentVariables=[
        codebuild.EnvironmentVariable(
            Name="s3location",
            Value=f"",
            Type="PLAINTEXT"
    ),
    codebuild.EnvironmentVariable(
            Name="env",
            Value=f"{env_prefix}",
            Type="PLAINTEXT"
    ),
    codebuild.EnvironmentVariable(
            Name="filetoprocess",
            Value="",
            Type="PLAINTEXT"
    ),
    codebuild.EnvironmentVariable(
            Name="fileparts",
            Value="4",
            Type="PLAINTEXT"
    )],
    PrivilegedMode=False
    #set the timeout to 5 hours
    
    # Add other environment properties as needed
)

# logs_config = AWSObject(
#     "AWS::CodeBuild::LogsConfig",
#     {
#         "CloudWatchLogs": {
#             "Status": "ENABLED",
#             "GroupName": Ref(logs_group)
#         }
#     }
# )

artifacts = Artifacts(Type="NO_ARTIFACTS")

# Create the CodeBuild project resource
codebuild_project = codebuild.Project(
    "ServiceNowArtifactPurgeCodeBuildProject",
    Name=project_name_param_name,
    ServiceRole=Ref(codebuild_role),
    Source=source,
    VpcConfig=vpc_config,
    Environment=environment,
    Artifacts=artifacts,
    TimeoutInMinutes=300
    # Add other project configuration properties as needed
)

codebuild_resources = [security_group_codebuild, codebuild_project]