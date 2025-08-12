from cfn_flip import to_json
import os
import yaml
from config import *
from troposphere import (Ref, Tags)
from troposphere.apigateway import (Deployment, RestApi, Stage, ApiKey, UsagePlan, UsagePlanKey, ApiStage, StageKey)

# Create Rest Api

dirname = os.path.dirname(__file__)
filename = os.path.join(dirname, 'swagger.yaml')
with open(filename) as f:
    swagger_body = to_json(f.read(), clean_up=True)


rest_api = RestApi(
    "SCPDocumentGeneratorAPI",
    Name=f"{pdf_generator_app_name}-SCP-{env_prefix}-API",    
    Body=yaml.full_load(swagger_body),
    ApiKeySourceType="HEADER",
    Tags=Tags(
        {
            **{"Name": f"{pdf_generator_app_name}-{env_prefix}"},
            **pdf_generator_common_tags
        }
    )
)

# Create a deployment and stage
deployment = Deployment(
    "APIDeployment",
    RestApiId=Ref(rest_api)
)

stage = Stage(
    'APIStage',
    StageName=apiStages[0],
    RestApiId=Ref(rest_api),
    DeploymentId=Ref(deployment),
    Variables={
        "stage": apiStages[0]
    }
)

# Create an API key
api_key = ApiKey(
    "SCPDocumentGeneratorAPIKey",
    Name=f"{pdf_generator_app_name}-SCP-{env_prefix}-APIKey",
    Enabled=True,
    StageKeys=[
        StageKey(
            RestApiId= Ref(rest_api),
            StageName= Ref(stage)
        )
    ],
    Tags=Tags(
        {
            **{"Name": f"{pdf_generator_app_name}-{env_prefix}"},
            **pdf_generator_common_tags
        }
    )
)

# Create a usage plan
usage_plan = UsagePlan(
    "SCPDocumentGeneratorAPIUsagePlan",
    UsagePlanName=f"{pdf_generator_app_name}-SCP-{env_prefix}-UsagePlan",
    ApiStages=[
        ApiStage(
            ApiId=Ref(rest_api),
            Stage=Ref(stage)
        )
    ],
    Tags=Tags(
        {
            **{"Name": f"{pdf_generator_app_name}-{env_prefix}"},
            **pdf_generator_common_tags
        }
    )
)

# Associate the API key with the usage plan
usage_plan_key = UsagePlanKey(
    "SCPDocumentGeneratorAPIUsagePlanKey",
    KeyId=Ref(api_key),
    KeyType="API_KEY",
    UsagePlanId=Ref(usage_plan)
)

api_resources = [rest_api, deployment, stage, api_key, usage_plan, usage_plan_key]