from troposphere import Parameter, Ref, AWSObject, AWSProperty, codebuild,iam, logs, ImportValue,Sub
from troposphere.codebuild import Artifacts
from config import *
from resources.aws_vpc import *


#CodeBuild role
codebuild_role_policy = iam.Policy(
    "CodeBuildRolePolicy",
    PolicyName="CodeBuildRolePolicy",    
    PolicyDocument={
        "Version": "2012-10-17",
        "Statement": [{
            "Effect": "Allow",
            "Action": ["s3:*"],
            "Resource": ["*"]
        },
        {
            "Effect": "Allow",
            "Action": [
                "ec2:CreateNetworkInterface",
                "ec2:DescribeDhcpOptions",
                "ec2:DescribeNetworkInterfaces",
                "ec2:DeleteNetworkInterface",
                "ec2:DescribeSubnets",
                "ec2:DescribeSecurityGroups",
                "ec2:DescribeVpcs"
            ],
            "Resource": "*"
        },
        {
            "Effect": "Allow",
            "Action": [
                "ec2:CreateNetworkInterfacePermission"
            ],
            "Resource": f"arn:aws:ec2:ap-southeast-2:{account_id}:network-interface/*",
            "Condition": {
                "StringEquals": {
                    "ec2:Subnet": [private_subnet_a_arn, private_subnet_b_arn],
                    "ec2:AuthorizedService": "codebuild.amazonaws.com"
                }
            }
        },
        {
            "Effect": "Allow",
            "Resource": [
                f"arn:aws:logs:ap-southeast-2:{account_id}:log-group:/aws/codebuild/ServiceNowArtifactPurgeCodeBuildProject",
                f"arn:aws:logs:ap-southeast-2:{account_id}:log-group:/aws/codebuild/ServiceNowArtifactPurgeCodeBuildProject:*",
                f"arn:aws:logs:ap-southeast-2:{account_id}:log-group:/aws/codebuild/*"
            ],
            "Action": [
                "logs:CreateLogGroup",
                "logs:CreateLogStream",
                "logs:PutLogEvents"
            ]
        },
        {
            "Action": [
                "secretsmanager:*",
                "cloudformation:CreateChangeSet",
                "cloudformation:DescribeChangeSet",
                "cloudformation:DescribeStackResource",
                "cloudformation:DescribeStacks",
                "cloudformation:ExecuteChangeSet",
                "ec2:DescribeSecurityGroups",
                "ec2:DescribeSubnets",
                "ec2:DescribeVpcs",
                "kms:DescribeKey",
                "kms:ListAliases",
                "kms:ListKeys",
                "lambda:ListFunctions",
                "rds:DescribeDBClusters",
                "rds:DescribeDBInstances",
                "redshift:DescribeClusters",
                "tag:GetResources",
                "sqs:SendMessage"
            ],
            "Effect": "Allow",
            "Resource": "*"
        },
        {
            "Effect": "Allow",
            "Action": [
                "codebuild:CreateReportGroup",
                "codebuild:CreateReport",
                "codebuild:UpdateReport",
                "codebuild:BatchPutTestCases",
                "codebuild:BatchPutCodeCoverages"
            ],
            "Resource": [
                f"arn:aws:codebuild:ap-southeast-2:{account_id}:report-group/ServenowArtifactPurgeCodeBuildProject{env_prefix}"
            ]
        },
        {
            "Effect":"Allow",
            "Action":["codebuild:StartBuild"],
            "Resource":[f"arn:aws:codebuild:ap-southeast-2:{account_id}:report-group/ServenowArtifactPurgeCodeBuildProject{env_prefix}"]
        },
        {
            "Effect":"Allow",
            "Action":["events:PutTargets"],
            "Resource":"*"
        }]
    }
)

#IAM role
codebuild_role = iam.Role(
    "CodeBuildRole",
    ManagedPolicyArns=[
        "arn:aws:iam::aws:policy/AmazonS3FullAccess",
        "arn:aws:iam::aws:policy/AmazonSNSFullAccess",        
        "arn:aws:iam::aws:policy/AmazonSSMReadOnlyAccess"
    ],
    AssumeRolePolicyDocument={
        "Version": "2012-10-17",
        "Statement": [{
            "Effect": "Allow",
            "Principal": {"Service": "codebuild.amazonaws.com"},
            "Action": "sts:AssumeRole"
        }]
    },
    Policies=[codebuild_role_policy]
)

# Export the role for use in other files
codebuild_iam_resources = [codebuild_role]
