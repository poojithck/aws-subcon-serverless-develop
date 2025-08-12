from config import region, account_id, stack_name, env_prefix
from troposphere import GetAtt
from resources.sqs_sqs import GetAtt
from troposphere.stepfunctions import StateMachine
from troposphere.iam import Role, Policy

queueUrl = f"https://sqs.{region}.amazonaws.com/{account_id}/Media-Deduplication-Queue-{env_prefix.upper()}"
queueArn = f"arn:aws:sqs:{region}:{account_id}:Media-Deduplication-Queue-{env_prefix.upper()}"

state_machine_role = Role(
        "StateMachineExecutionRole",
        ManagedPolicyArns=["arn:aws:iam::aws:policy/service-role/AWSLambdaRole"],
        AssumeRolePolicyDocument={
            "Version": "2012-10-17",
            "Statement": [
                {
                    "Effect": "Allow",
                    "Principal": {"Service": "states.amazonaws.com"},
                    "Action": "sts:AssumeRole",
                }
            ],
        },
        Policies=[
            Policy(
                PolicyName="StepFunctionLambdaInvokePolicy",
                PolicyDocument={
                    "Version": "2012-10-17",
                    "Statement": [
                        {
                            "Effect": "Allow",
                            "Action": [
                                "lambda:InvokeFunction",
                                "sqs:receivemessage",
                                "sqs:deleteMessage",
                                "iam:PassRole"
                            ],
                            "Resource": [
                                f"arn:aws:lambda:{region}:{account_id}:function:{stack_name}-dedup-s3",
                                queueArn
                            ],
                        }
                    ],
                },
            )
        ],
    )

# Create State Machine Resource
state_machine = StateMachine(
        "DeduplicationStateMachine",
        StateMachineName = f"{stack_name}-DeduplicationStateMachine",
        DefinitionString= """{
            "Comment": "A state machine to deduplicate the artefacts downloaded by media solution",
            "StartAt": "Wait",
            "States": {                
                "Wait": {
                    "Type": "Wait",
                    "Next": "Deduplicate artefacts",
                    "TimestampPath": "$.DelayTimeStamp"
                },
                "Deduplicate artefacts": {
                    "Type": "Task",
                    "Resource": "arn:aws:states:::lambda:invoke",                    
                    "Parameters": {
                        "Payload.$": "$",
                        "FunctionName": "arn:aws:lambda:"""+region+""":"""+account_id+""":function:"""+stack_name+"""-dedup-s3"
                    },
                    "Next": "DeleteMessage",                    
                    "ResultPath": null
                },
                "DeleteMessage": {
                    "Type": "Task",
                    "Parameters": {
                        "ReceiptHandle.$": "$.ReceiptHandle",
                        "QueueUrl": \""""+queueUrl+"""\"
                    },
                    "Resource": "arn:aws:states:::aws-sdk:sqs:deleteMessage",
                    "End": true
                }
            }
        }""",
        RoleArn=GetAtt(state_machine_role, "Arn"),
    )



statemachine_resources = [state_machine, state_machine_role]
