from troposphere import GetAtt
from troposphere.sqs import Queue, RedrivePolicy, QueuePolicy

from config import *

def get_queue_with_defaults(logical_name, queue_name, is_fifo=False):
    if is_fifo:
        if not queue_name.endswith('.fifo'):
            queue_name = f"{queue_name}.fifo"
        return Queue(
            logical_name,
            QueueName=queue_name,
            VisibilityTimeout=900,
            MaximumMessageSize=262144,
            MessageRetentionPeriod=1209600,
            ReceiveMessageWaitTimeSeconds=0,
            FifoQueue=True,
            ContentBasedDeduplication=True
        )
    return Queue(
        logical_name,
        QueueName=queue_name,
        VisibilityTimeout=900,
        MaximumMessageSize=262144,
        MessageRetentionPeriod=1209600,
        ReceiveMessageWaitTimeSeconds=0
    )


def get_sqs_queues(queue_configs):
    queues = []
    for queue_config in queue_configs:
        logical_name = queue_config['logical_name']
        is_fifo = queue_config.get('fifo', False)
        sqs_queue = get_queue_with_defaults(logical_name, queue_config['name'], is_fifo)

        if queue_config['dead_letter_queue'] is not None:
            dlq = get_queue_with_defaults(
                f"{logical_name}DLQ", queue_config['dead_letter_queue']['name'], is_fifo)
            queues.append(dlq)
            redrive_policy = RedrivePolicy(
                deadLetterTargetArn=GetAtt(f"{logical_name}DLQ", "Arn"),
                maxReceiveCount=queue_config['dead_letter_queue']['max_receive_count']
            )
            sqs_queue.RedrivePolicy = redrive_policy

        queues.append(sqs_queue)
    return queues


sqs_queues = get_sqs_queues(queues_for(env_prefix))

artefact_downloader_dlq = Queue(
        f"ArtefactDownloaderEventBridgeDLQ{env_prefix}",
        QueueName=f"ArtefactDownloaderEventBridgeDLQ-{env_prefix}"
    )

media_deduplication_queue_policy = QueuePolicy(
    "MediaDedupQueuePolicy",
    Queues=[Ref("DeduplicationQueue")],
    PolicyDocument={
        "Version": "2012-10-17",
        "Statement": [            
            {
                "Effect": "Allow",
                "Principal": {
                    "AWS": f"arn:aws:iam::{unmaccount_id}:role/aws-serverless-nbn-media-{env_prefix}-MediaListHandler-ap-southeast-2"
                },
                "Action": "sqs:SendMessage",
                "Resource": f"arn:aws:sqs:ap-southeast-2:{account_id}:Media-Deduplication-Queue-{env_prefix.upper()}"
            }
        ]
    }
)


sqs_sns_resources = [sqs_queues, artefact_downloader_dlq, media_deduplication_queue_policy]
