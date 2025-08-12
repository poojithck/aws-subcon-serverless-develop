import troposphere
from config import *
from troposphere import Output, Parameter, Ref, Template
from troposphere.dynamodb import (KeySchema, AttributeDefinition,
                                  ProvisionedThroughput)
from troposphere.dynamodb import Table

dynamodb_resources_outputs = []

dymdbTab_SCPToSnowMediaUploadRequest = Table(
    "SCPToSnowMediaUploadRequest",
    TableName = f"{DYNAMO_DB_TABLE_NAME_SCP_TO_SNOW}-{env_prefix.upper()}",
    AttributeDefinitions=[
        AttributeDefinition(
            AttributeName="conversationId",
            AttributeType="S"
        ),
        AttributeDefinition(
            AttributeName="RequestDateTimeUtcTicks",
            AttributeType="S"
        )        
    ],
    KeySchema=[
        KeySchema(
            AttributeName="conversationId",
            KeyType="HASH"
        ),
        KeySchema(
            AttributeName="RequestDateTimeUtcTicks",
            KeyType="RANGE"
        )         
    ],    
    BillingMode="PAY_PER_REQUEST"
)

dynamodb_resources = [dymdbTab_SCPToSnowMediaUploadRequest]