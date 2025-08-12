from troposphere import Template
from resources.s3 import s3_resources
from resources.aws_lambda import lambda_resources
from resources.lambda_iam import lambda_iam_resources
from resources.sqs_sqs import sqs_sns_resources
from resources.codebuild import codebuild_resources
from resources.codebuildiam import codebuild_iam_resources
from resources.ssm import ssm_resources
from resources.dynamodb import dynamodb_resources, dynamodb_resources_outputs
from resources.eventbridge import eventbridge_resources
from resources.state_machine import statemachine_resources
from resources.api_gateway import api_resources
from resources.api_gateway_iam import api_gateway_iam_resources

t = Template()

t.set_version('2010-09-09')
t.set_description("SUBCON-SERVERLESS")
t.set_transform('AWS::Serverless-2016-10-31')


resources = s3_resources + lambda_iam_resources + lambda_resources + eventbridge_resources + statemachine_resources + sqs_sns_resources + codebuild_resources + codebuild_iam_resources + ssm_resources + dynamodb_resources + api_resources + api_gateway_iam_resources

outputs = []


for resource in resources:
    t.add_resource(resource)

for output in outputs:
    t.add_output(output)


# Finally, write the template to a file
with open('cfn.yaml', 'w+') as f:
    f.write(t.to_yaml())