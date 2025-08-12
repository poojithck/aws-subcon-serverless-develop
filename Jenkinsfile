/* groovylint-disable LineLength, NestedBlockDepth */
@Library('ciinabox') _

def slackInfo(message) {
    def currentTime = java.time.LocalTime.now().format(java.time.format.DateTimeFormatter.ofPattern('HH:mm:ss'))
    slackSend color: '#7dc141', channel: '#jenkins', message: "${currentTime} <${env.BUILD_URL} | [${env.PIPELINE}] - ${env.GIT_COMMIT.substring(0, 7)}> | ${message}"
}
def slackError(message) {
    def currentTime = java.time.LocalTime.now().format(java.time.format.DateTimeFormatter.ofPattern('HH:mm:ss'))
    slackSend color: '#e80d4b', channel: '#jenkins', message: "${currentTime} <${env.BUILD_URL} | [${env.PIPELINE}] - ${env.GIT_COMMIT.substring(0, 7)}> | ${message}"
}

echo "Running ${env.BUILD_ID} on ${env.JENKINS_URL}"
echo "Running ${env.BUILD_NUMBER} on ${env.JENKINS_URL}"

pipeline {
    environment {
        HOME = '/tmp'
        STACK_NAME = 'subcon-serverless'
        REGION = 'ap-southeast-2'        
        OPS_ACCOUNT_ID = '520057317158'        
        AWS_REGION = 'ap-southeast-2'
        TEMPLATE_NAME = 'cfn.yaml'
        TEMPLATE_EXPORT_NAME = 'output.yaml'
        S3_BUCKET = 'ciinabox-ci2-ap-southeast-2-520057317158'
        CF_TEMPLATE_URL = 'https://s3-ap-southeast-2.amazonaws.com/ciinabox-ci2-ap-southeast-2-520057317158/cloudformation/subcon-serverless/'
        DEV_ACCOUNT_ID = '638325003329'
        TEST_ACCOUNT_ID = '638325003329'
        UAT_ACCOUNT_ID = '708477449728'
        PROD_ACCOUNT_ID = '708477449728'
        CIINABOX_ROLE = 'ciinabox'
        PROJECT_LOCATION = 'src/lambda/scp-image-thumbnails/scp-image-thumbnails.csproj'
        S3_DEDUP_PROJECT_LOCATION = 'src/lambda/scp-dedup-s3/scp-dedup-s3.csproj'
        DEDUP_TRIGGER_PROJECT_LOCATION = 'src/lambda/dedup-statemachine-trigger/dedup-statemachine-trigger.csproj'
        DELETE_SNOW_ARTIFACT_SPLITTER_PROJECT_LOCATION = 'src/lambda/delete-servicenow-artifact-input-file-splitter/delete-servicenow-artifact-input-file-splitter.csproj'
        DELETE_SNOW_ARTIFACT_CHECKER_PROJECT_LOCATION = 'src/lambda/delete-servicenow-artifact-s3-checker/delete-servicenow-artifact-s3-checker.csproj'
        DELETE_SNOW_ARTIFACT_DOWNLOADER_PROJECT_LOCATION = 'src/lambda/delete-servicenow-artifact-downloader/delete-servicenow-artifact-downloader.csproj'
        DELETE_SNOW_ARTIFACT_PROJECT_LOCATION = 'src/lambda/delete-servicenow-artifact/delete-servicenow-artifact.csproj'
        SNOW_ARTIFACT_UPLOAD_PROJECT_LOCATION = 'src/lambda/SendArtifactsToServiceNow/SendArtifactsToServiceNow.csproj'
        PDF_GENERATOR_SUBMIT_PROJECT_LOCATION = 'src/lambda/pdf-generator-submit/pdf-generator-submit.csproj'
        PDF_GENERATOR_DOWNLOAD_PROJECT_LOCATION = 'src/lambda/pdf-generator-download/pdf-generator-download.csproj'
        LAMBDA_CODE_THUMBNAILS_ZIP = 'subcon-serverless-thumbnails.zip'
        LAMBDA_CODE_S3_DEDUP_ZIP = 'subcon-serverless-s3-dedup.zip'
        LAMBDA_CODE_DEDUP_TRIGGER_ZIP = 'subcon-serverless-dedup-trigger.zip'
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP = 'subcon-serverless-delete-snow-artifact-splitter.zip'
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP = 'subcon-serverless-delete-snow-artifact-checker.zip'
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP = 'subcon-serverless-delete-snow-artifact-downloader.zip'
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP = 'subcon-serverless-delete-snow-artifact.zip'
        LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP = 'subcon-serverless-upload-snow-artifact.zip'
        LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP = 'subcon-serverless-pdf-gen-submit.zip'
        LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP = 'subcon-serverless-pdf-gen-download.zip'
        DEV_ROLE_ARN = 'arn:aws:iam::638325003329:role/ciinabox'
        TEST_ROLE_ARN = 'arn:aws:iam::638325003329:role/ciinabox'
        UAT_ROLE_ARN = 'arn:aws:iam::708477449728:role/ciinabox'
        PROD_ROLE_ARN = 'arn:aws:iam::708477449728:role/ciinabox'
        S3_BUILD_LOCATION = "s3://${env.S3_BUCKET}/cloudformation/${env.STACK_NAME}/${env.BRANCH_NAME}/${env.BUILD_NUMBER}"
        S3_BUILD_KEYPATH = "cloudformation/${env.STACK_NAME}/${env.BRANCH_NAME}/${env.BUILD_NUMBER}"
        LAMBDA_CODE_THUMBNAILS_S3_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_THUMBNAILS_ZIP}"
        LAMBDA_CODE_S3_DEDUP_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_S3_DEDUP_ZIP}"
        LAMBDA_CODE_DEDUP_TRIGGER_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_DEDUP_TRIGGER_ZIP}"
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP}"
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP}"
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP}"
        LAMBDA_CODE_DELETE_SNOW_ARTIFACT_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP}"
        LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP}"
        LAMBDA_CODE_PDF_GENERATOR_SUBMIT_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP}"
        LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_URL = "${env.S3_BUILD_LOCATION}/${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP}"
    }
    agent {
        dockerfile {
            filename 'Dockerfile.build'
        }
    }
    stages {
        stage('Prepare') {
            steps {
                script {
                    if (env.BRANCH_NAME == 'develop') {
                        env.AWS_ENV = 'dev'
                        env.ROLE_ARN = "${env.DEV_ROLE_ARN}"
                        env.CFN_ENV = 'DEV'
                        env.ASPNETCORE_ENVIRONMENT = 'Development'
          } else if (env.BRANCH_NAME == 'test') {
                        env.AWS_ENV = 'test'
                        env.ROLE_ARN = "${env.TEST_ROLE_ARN}"
                        env.CFN_ENV = 'TEST'
                        env.ASPNETCORE_ENVIRONMENT = 'Test'
          } else if (env.BRANCH_NAME == 'uat') {
                        env.AWS_ENV = 'uat'
                        env.ROLE_ARN = "${env.UAT_ROLE_ARN}"
                        env.CFN_ENV = 'UAT'
                        env.ASPNETCORE_ENVIRONMENT = 'UAT'
                        timeout(time: 2, unit: 'HOURS') {
                            input message: 'Are you sure you want to deploy to UAT?', ok: 'Yes'
                        }
          } else if (env.BRANCH_NAME == 'master') {
                        env.AWS_ENV = 'prod'
                        env.ROLE_ARN = "${env.PROD_ROLE_ARN}"
                        env.CFN_ENV = 'PROD'
                        env.ASPNETCORE_ENVIRONMENT = 'Production'
                        timeout(time: 2, unit: 'HOURS') {
                            input message: 'Are you sure you want to deploy to PRODUCTION?', ok: 'Yes'
                        }
          } else {
                        error 'Unknown GIT branch, cannot continue.'
                    }

                    sh 'set'
                }
            }
        }
        stage('Build') {
            steps {
                println "Building JOB_NAME: ${env.JOB_NAME}, BUILD_ID: ${env.BUILD_ID}"
                println "Git branch: ${env.BRANCH_NAME} for AWS env: ${env.AWS_ENV}"

                println "BUILD_URL: ${env.BUILD_URL}"
                println "WORKSPACE: ${env.WORKSPACE}"

                println "ROLE_ARN: ${env.ROLE_ARN}"
                println "STACK_NAME: ${env.STACK_NAME}"
                println "PROJECT_URL: ${env.PROJECT_URL}"

                sh 'dotnet --version'

                println "Build ${PROJECT_LOCATION}"
                sh "dotnet build ${PROJECT_LOCATION}"

                println "Build ${S3_DEDUP_PROJECT_LOCATION}"
                sh "dotnet build ${S3_DEDUP_PROJECT_LOCATION}"

                println "Build ${DEDUP_TRIGGER_PROJECT_LOCATION}"
                sh "dotnet build ${DEDUP_TRIGGER_PROJECT_LOCATION}"

                println "Build ${DELETE_SNOW_ARTIFACT_SPLITTER_PROJECT_LOCATION}"
                sh "dotnet build ${DELETE_SNOW_ARTIFACT_SPLITTER_PROJECT_LOCATION}"
                
                println "Build ${DELETE_SNOW_ARTIFACT_CHECKER_PROJECT_LOCATION}"
                sh "dotnet build ${DELETE_SNOW_ARTIFACT_CHECKER_PROJECT_LOCATION}"

                println "Build ${DELETE_SNOW_ARTIFACT_DOWNLOADER_PROJECT_LOCATION}"
                sh "dotnet build ${DELETE_SNOW_ARTIFACT_DOWNLOADER_PROJECT_LOCATION}"
                
                println "Build ${DELETE_SNOW_ARTIFACT_PROJECT_LOCATION}"
                sh "dotnet build ${DELETE_SNOW_ARTIFACT_PROJECT_LOCATION}"

                println "Build ${SNOW_ARTIFACT_UPLOAD_PROJECT_LOCATION}"
                sh "dotnet build ${SNOW_ARTIFACT_UPLOAD_PROJECT_LOCATION}"

                println "Build ${PDF_GENERATOR_SUBMIT_PROJECT_LOCATION}"
                sh "dotnet build ${PDF_GENERATOR_SUBMIT_PROJECT_LOCATION}"

                println "Build ${PDF_GENERATOR_DOWNLOAD_PROJECT_LOCATION}"
                sh "dotnet build ${PDF_GENERATOR_DOWNLOAD_PROJECT_LOCATION}"
            }
        }        
        stage('Deploy') {
            steps {
                println "Deploying ${env.BRANCH_NAME} to ${env.AWS_ENV}"                         

            /* Build and upload the code. Overwrite everytime*/
            /*sh "pip3 install troposphere virtualenvwrapper"*/

                sh 'pwd'

                println 'Publishing project scp-image-thumbnails.csproj'

                sh 'dotnet publish src/lambda/scp-image-thumbnails/scp-image-thumbnails.csproj -o ~/published/scp-image-thumbnails'

                println 'Publish command executed'

                sh "cd ~/published/scp-image-thumbnails && zip -r9 ~/published/${env.LAMBDA_CODE_THUMBNAILS_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_THUMBNAILS_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_THUMBNAILS_ZIP} ${env.LAMBDA_CODE_THUMBNAILS_S3_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_THUMBNAILS_ZIP} to ${env.LAMBDA_CODE_THUMBNAILS_S3_URL}"

                /* Build and upload dedup trigger function */
                println 'Publishing project dedup-statemachine-trigger.csproj'

                sh 'dotnet publish src/lambda/dedup-statemachine-trigger/dedup-statemachine-trigger.csproj -o ~/published/dedup-statemachine-trigger'

                println 'Publish command executed'

                sh "cd ~/published/dedup-statemachine-trigger && zip -r9 ~/published/${env.LAMBDA_CODE_DEDUP_TRIGGER_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_DEDUP_TRIGGER_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_DEDUP_TRIGGER_ZIP} ${env.LAMBDA_CODE_DEDUP_TRIGGER_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_DEDUP_TRIGGER_ZIP} to ${env.LAMBDA_CODE_DEDUP_TRIGGER_URL}"

            /* Build and upload s3 dedup function */
                println 'Publishing project scp-dedup-s3.csproj'

                sh 'dotnet publish src/lambda/scp-dedup-s3/scp-dedup-s3.csproj -o ~/published/scp-dedup-s3'

                println 'Publish command executed'

                sh "cd ~/published/scp-dedup-s3 && zip -r9 ~/published/${env.LAMBDA_CODE_S3_DEDUP_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_S3_DEDUP_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_S3_DEDUP_ZIP} ${env.LAMBDA_CODE_S3_DEDUP_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_S3_DEDUP_ZIP} to ${env.LAMBDA_CODE_S3_DEDUP_URL}"

                /* Build and upload delete snow artifact splitter lambda */
                println 'Publishing project delete-servicenow-artifact-input-file-splitter.csproj'

                sh 'dotnet publish src/lambda/delete-servicenow-artifact-input-file-splitter/delete-servicenow-artifact-input-file-splitter.csproj -o ~/published/delete-servicenow-artifact-input-file-splitter'

                println 'Publish command executed'

                sh "cd ~/published/delete-servicenow-artifact-input-file-splitter && zip -r9 ~/published/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP} ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_ZIP} to ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_SPLITTER_URL}"

                /* Build and upload delete snow artifact checker lambda */
                println 'Publishing project delete-servicenow-artifact-s3-checker.csproj'

                sh 'dotnet publish src/lambda/delete-servicenow-artifact-s3-checker/delete-servicenow-artifact-s3-checker.csproj -o ~/published/delete-servicenow-artifact-s3-checker'

                println 'Publish command executed'

                sh "cd ~/published/delete-servicenow-artifact-s3-checker && zip -r9 ~/published/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP} ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_ZIP} to ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_CHECKER_URL}"

                /* Build and upload delete snow artifact downloader lambda */
                println 'Publishing project delete-servicenow-artifact-downloader.csproj'

                sh 'dotnet publish src/lambda/delete-servicenow-artifact-downloader/delete-servicenow-artifact-downloader.csproj -o ~/published/delete-servicenow-artifact-downloader'

                println 'Publish command executed'

                sh "cd ~/published/delete-servicenow-artifact-downloader && zip -r9 ~/published/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP} ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_ZIP} to ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_DOWNLOADER_URL}"

            /* Build and upload delete snow artifact lambda */
                println 'Publishing project delete-servicenow-artifact.csproj'

                sh 'dotnet publish src/lambda/delete-servicenow-artifact/delete-servicenow-artifact.csproj -o ~/published/delete-servicenow-artifact'

                println 'Publish command executed'

                sh "cd ~/published/delete-servicenow-artifact && zip -r9 ~/published/${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP} ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_ZIP} to ${env.LAMBDA_CODE_DELETE_SNOW_ARTIFACT_URL}"

                /* Build and upload snow artifact upload lambda */
                println 'Publishing project SendArtifactsToServiceNow.csproj'

                sh 'dotnet publish src/lambda/SendArtifactsToServiceNow/SendArtifactsToServiceNow.csproj -o ~/published/upload-servicenow-artifact'

                println 'Publish command executed'

                sh "cd ~/published/upload-servicenow-artifact && zip -r9 ~/published/${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP} ${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_ZIP} to ${env.LAMBDA_CODE_UPLOAD_SNOW_ARTIFACT_URL}"                

                /* Build and upload pdf generator submit lambda */
                println 'Publishing project pdf-generator-submit.csproj'

                sh 'dotnet publish src/lambda/pdf-generator-submit/pdf-generator-submit.csproj -o ~/published/pdf-generator-submit'

                println 'Publish command executed'

                sh "cd ~/published/pdf-generator-submit && zip -r9 ~/published/${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP} ${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_ZIP} to ${env.LAMBDA_CODE_PDF_GENERATOR_SUBMIT_URL}"

                /* Build and upload pdf generator download lambda */
                println 'Publishing project pdf-generator-download.csproj'

                sh 'dotnet publish src/lambda/pdf-generator-download/pdf-generator-download.csproj -o ~/published/pdf-generator-download'

                println 'Publish command executed'

                sh "cd ~/published/pdf-generator-download && zip -r9 ~/published/${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP} *"

                println "Created Zip ${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP}"

                sh "cd ~/published && aws s3 cp ${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP} ${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_URL}"

                println "Copied Zip ${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_ZIP} to ${env.LAMBDA_CODE_PDF_GENERATOR_DOWNLOAD_URL}"

                println 'Creating cloudformation'

            /* Generate CFN template -- LAMBDA_CODE_S3_URL is used as env variable */
                sh 'cd src/cloudformation'
                sh 'python3 src/cloudformation/cfn.py'
                sh "aws cloudformation package --template ${env.TEMPLATE_NAME} --s3-prefix ${env.S3_BUILD_KEYPATH} --s3-bucket ${env.S3_BUCKET} --output-template ${env.TEMPLATE_EXPORT_NAME}"
                sh "aws s3 cp ${env.TEMPLATE_EXPORT_NAME} ${env.S3_BUILD_LOCATION}/${env.TEMPLATE_EXPORT_NAME}"
                sh 'set +x'

                /* Assume role and export variables*/
                sh '''
              #!/bin/bash

              SESSION_NAME="jenkins"
              OUTPUT_TRANSFORM="--query Credentials.[AccessKeyId,SecretAccessKey,SessionToken] --output text"
              ASSUME_CMD="aws sts assume-role --output text --role-arn $ROLE_ARN --role-session-name $SESSION_NAME $OUTPUT_TRANSFORM"
              RESULTS=`$ASSUME_CMD`
              AWS_ACCESS_KEY_ID_ENV=`echo $RESULTS | cut -d' ' -f1`
              AWS_SECRET_ACCESS_KEY_ENV=`echo $RESULTS | cut -d' ' -f2`
              AWS_SESSION_TOKEN_ENV=`echo $RESULTS | cut -d' ' -f3`
              echo -n $AWS_ACCESS_KEY_ID_ENV > AWS_ACCESS_KEY_ID_FILE
              echo -n $AWS_SECRET_ACCESS_KEY_ENV > AWS_SECRET_ACCESS_KEY_FILE
              echo -n $AWS_SESSION_TOKEN_ENV > AWS_SESSION_TOKEN_FILE

            '''
            /* Set environment variables*/
               script {
                   env.AWS_ACCESS_KEY_ID = readFile('AWS_ACCESS_KEY_ID_FILE')
                   env.AWS_SECRET_ACCESS_KEY = readFile('AWS_SECRET_ACCESS_KEY_FILE')
                   env.AWS_SESSION_TOKEN = readFile('AWS_SESSION_TOKEN_FILE')
               }
                
                println "AWS_ACCESS_KEY_ID ${env.AWS_ACCESS_KEY_ID}"
                println "AWS_SECRET_ACCESS_KEY ${env.AWS_SECRET_ACCESS_KEY}"
                println "AWS_SESSION_TOKEN ${env.AWS_SESSION_TOKEN}"
                
            /* Deploy stack*/
                println "cloudformation deploy"                
                sh "AWS_ACCESS_KEY_ID=${env.AWS_ACCESS_KEY_ID} AWS_SECRET_ACCESS_KEY=${env.AWS_SECRET_ACCESS_KEY} AWS_SESSION_TOKEN=${env.AWS_SESSION_TOKEN} aws --region ${env.AWS_REGION} cloudformation deploy --stack-name ${env.STACK_NAME}-${env.CFN_ENV} --template-file ${env.TEMPLATE_EXPORT_NAME} --capabilities CAPABILITY_IAM --no-fail-on-empty-changeset"

                println 'Deploying stack'       

                script {
                    // For some reason slack notification when deploying to production was commented off. Honouring that.
                    if (env.AWS_ENV != 'prod') {
                        slackInfo "Deployed ${env.BRANCH_NAME} to ${env.AWS_ENV}"
                    }
                }
            }
        }
    }
}
