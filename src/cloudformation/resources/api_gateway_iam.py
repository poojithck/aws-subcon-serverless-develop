from troposphere.awslambda import (Permission)
from resources.aws_lambda import lambda_pdf_generator_submit
from config import *


pdf_generator_submit_lambda_permission =  Permission(
    "InvokePDFSubmitLambdaPermission",
    Action="lambda:InvokeFunction",
    FunctionName=Ref(lambda_pdf_generator_submit),
    Principal="apigateway.amazonaws.com"
)



api_gateway_iam_resources = [pdf_generator_submit_lambda_permission]