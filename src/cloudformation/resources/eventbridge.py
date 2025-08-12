from config import *
from troposphere import (GetAtt, ImportValue)
from troposphere.events import Rule, Target, Archive, DeadLetterConfig
from resources.aws_lambda import lambda_delete_snow_artifact_downloader, lambda_pdf_generator_download
from resources.sqs_sqs import artefact_downloader_dlq

artefact_download_event_pattern = {
        "source": [f"delete-servicenow-artifact-functions-{env_prefix}"],
        "detail-type": ["downloadArtefact"],
    }

downloader_lambda_event_bridge_rule = Rule(
    "SnowArtefactDownloadEventBridgeRule",
    EventPattern=artefact_download_event_pattern,
    State="ENABLED",
    Targets=[
        Target(
            "deletesnowartifactdownloadertarget",
            Arn=GetAtt(lambda_delete_snow_artifact_downloader,"Arn"),
            Id="deletesnowartifactdownloader",
            DeadLetterConfig=DeadLetterConfig(Arn=GetAtt(artefact_downloader_dlq,"Arn"))
        )
    ]
)

downloader_lambda_event_archive = Archive(
    "ArtefactDownloaderArchive",
    ArchiveName=f"ArtefactDownloaderArchive-{env_prefix}",
    Description="An Archive to store events sent to initiate download of the artefacts from ServiceNow",
    SourceArn=f"arn:aws:events:ap-southeast-2:{account_id}:event-bus/{default_eventbus_name}",
    EventPattern=artefact_download_event_pattern,
    RetentionDays=30  
)

pdf_generated_event_pattern = {
        # "source": [f"delete-servicenow-artifact-functions-{env_prefix}"],
        "detail-type": ["documentGenerated"]
    }

pdf_generator_download_lambda_event_bridge_rule = Rule(
    "PDFGeneratorDownloadEventBridgeRule",
    EventPattern=pdf_generated_event_pattern,
    EventBusName=ImportValue(f'DocumentGeneratorEventBusName-{env_prefix}'),    
    State="ENABLED",
    Targets=[
        Target(
            "pdfgeneratordownloadtarget",
            Arn=GetAtt(lambda_pdf_generator_download,"Arn"),
            Id="pdfgeneratordownload"
        )
    ]
)

eventbridge_resources = [downloader_lambda_event_bridge_rule, downloader_lambda_event_archive,pdf_generator_download_lambda_event_bridge_rule]