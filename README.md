# Contractor Portal

## Systems & Accesses
These will all need to be provided by raising ServiceNow requests.

### AWS
| Environment | Account |
| --- | --- |
| DEV/TEST | 638325003329 |
| UAT/PROD | 708477449728 |

### Active Directory
| Group names |
| --- |
| Application - SCP - Portal Admins |
| Application - SCP - Portal Admins (Dev) |
| Application - SCP - Portal Admins (Test) |
| Application - SCP - Portal Admins (UAT) |
| Other group names for other roles as needed... |

Note: membership of the active directory groups gives you access to the SubConPortal application itself.

### SubConPortal
| Environment | URL |
| ---  | --- |
| Dev  | https://localhost:5001/ |
| Test | https://test.subconportal.servicestream.com.au/ |
| UAT  | https://uat.subconportal.servicestream.com.au/ |
| PROD | https://prod.subconportal.servicestream.com.au/ |

### API Gateway hosts
| Environment | Host |
| ---  | --- |
| Dev  | https://api.dev.subconportal.servicestream.com.au/ |
| Test | https://api.test.subconportal.servicestream.com.au/ |
| UAT  | https://api.uat.subconportal.servicestream.com.au/ |
| PROD | https://api.prod.subconportal.servicestream.com.au/ |

### Github
https://github.com/servicestream/aws-subcon-portal/

### Jenkins
https://jenkins.ci2.aws.servicestream.com.au/job/AWS-Microservices-new/job/aws-subcon-portal/

### AWS EC2 Application servers (Remote Desktop)
| Environment | Host/IP | Logon |
| --- | --- | --- |
| Dev | 10.179.10.48 | EC2AMAZ-DPHSP1H\Administrator |
| Test | 10.178.10.179 | EC2AMAZ-NDKVT5G\Administrator |
| UAT | 10.194.10.115 | EC2AMAZ-LU9BC7N\Administrator |
| PROD | 10.193.20.43 | EC2AMAZ-K59C75M\Administrator |
| Perf-Testing1 | 10.179.10.9 | EC2AMAZ-ON02MAE\Administrator |

Note: All Application servers run Windows Server 2016 and IIS 10.0.

### AWS RDS Database servers
| PostgreSQL | Host | User | Database |
| --- | --- | --- | --- |
| Dev | localhost | postgres | SubConPortal-DEV |
| Dev (n/a) | rds-subconportal-dev.ckozcf7gxeqb.ap-southeast-2.rds.amazonaws.com | AdminUser | subconportaldev |
| Test | rds-subconportal-test.ckozcf7gxeqb.ap-southeast-2.rds.amazonaws.com | AdminUser | subconportaltest |
| UAT | rds-subconportal-uat.cusglw71ra8j.ap-southeast-2.rds.amazonaws.com | AdminUser | subconportaluat |
| Prod | rds-subconportal-prod.cusglw71ra8j.ap-southeast-2.rds.amazonaws.com | AdminUser | subconportalprod |


## Development software and recommendations

#### VS Code
https://code.visualstudio.com/download

#### Visual Studio 2017
https://visualstudio.microsoft.com/  

#### .NET Core SDK v2.2
For now, use build v2.2.110 specifically
https://dotnet.microsoft.com/download/dotnet-core/2.2

#### PostgreSQL v11 
(see note below re: postgres user credentials)
https://www.postgresql.org/download/

#### GIT SCM
https://git-scm.com/downloads

#### Recent/supported versions of browsers:
Chrome, Firefox, Internet Explorer, Edge, Safari

#### Recent/supported versions of mobile devices:
Android, iOS

#### AWS CLI v2
https://docs.aws.amazon.com/cli/latest/userguide/install-cliv2.html

#### SQL clients
* pgAdmin https://www.pgadmin.org/download/
* DBeaver https://dbeaver.io/download/
* Any other SQL client you prefer ... 

#### AWS Toolkit for .NET 
* Visual Studio 2017 https://aws.amazon.com/visualstudio/
* VS Code https://docs.aws.amazon.com/toolkit-for-vscode/

#### VS Code Extensions
* AWS Toolkit (must be v1.18+) https://github.com/aws/aws-toolkit-vscode
* C# OmniSharp https://github.com/OmniSharp/omnisharp-vscode
* NuGet Gallery https://github.com/pcislo/vscode-nuget-gallery
* VS Code Solution Explorer https://github.com/fernandoescolar/vscode-solution-explorer

#### Other
Docker Desktop, Notepad++, Windows Terminal 

## Setting up the database
PostgreSQL Database has to be installed, setup and some initial steps done manually. 
For ease of development across multiple developers, we use a common set of credentials for the local (development) database. The admin user (postgres) should have been configured during installation. Refer to the appsettings file under [s3://ss.subconportal-dev/CodeDeploy/](https://s3.console.aws.amazon.com/s3/buckets/ss.subconportal-dev?prefix=CodeDeploy/) for the password.

Obtain a recent dump from another environment (lets say Test):
```
C:\Temp>"c:\Program Files\PostgreSQL\11\bin\pg_dump.exe" -n claims -c > test_dump.sql
```
- "-n claims" is required because we only want the "claims" schema.
- "-c" is required to ensure we "clean" (drop) any existing objects from the target (local) database.

Copy the file "test_dump.sql" to your local machine.

Log on to your local database eg: with psql:
```
C:\Temp>set PGHOST=localhost
C:\Temp>set PGPORT=5432
C:\Temp>set PGUSER=postgres
C:\Temp>set PGPASSWORD=<password>
C:\Temp>set PGCLIENTENCODING=utf-8
C:\Temp>"c:\Program Files\PostgreSQL\11\bin\psql.exe"
psql (11.5)
Type "help" for help.
postgres=#
```

Create the database, connect to the database, load the database and make some updates:
```
postgres=# CREATE DATABASE "SubConPortal-DEV";
CREATE DATABASE

postgres=# \c "SubConPortal-DEV"
You are now connected to database "SubConPortal-DEV" as user "postgres".

SubConPortal-DEV=# \i test_dump.sql
<lots and lots of output to set up the schema and loading the data>

SubConPortal-DEV=# ALTER DATABASE "SubConPortal-DEV" SET search_path TO claims;
ALTER DATABASE

SubConPortal-DEV=# update artefact set s3_path = replace(s3_path, 'ss.subconportal-test', 'ss.subconportal-dev') where s3_path like '%ss.subconportal-test%';
UPDATE 4539

SubConPortal-DEV=# update ref_contract_attribute set attribute_value_str = 'ss.artefacts-store-dev' where attribute_type = 'ARTEFACTSTORE' and contract_id in (11, 14, 15);
UPDATE 3

SubConPortal-DEV=# \q
C:\Temp>
```

## Set up AWS CLI default profile
```
C:\Temp>aws configure sso
SSO start URL []: https://ssmsso.awsapps.com/start/
SSO Region []: ap-southeast-2
There are 2 AWS accounts available to you.
Using the account ID 638325003329
There are 3 roles available to you.
Using the role name "PowerUserAccess"
CLI default client Region []: ap-southeast-2
CLI default output format []: json
```

## Login to AWS SSO
```
C:\Temp>aws sso login
Attempting to automatically open the SSO authorization page in your default browser.
If the browser does not open or you wish to use a different device to authorize this request, open the following URL:
https://device.sso.ap-southeast-2.amazonaws.com/
Then enter the code:
XXXX-XXXX
Successully logged into Start URL: https://ssmsso.awsapps.com/start/
```

## Copy access key and credentials to local machine
Access https://ssmsso.awsapps.com/start/ in your browser.
Click the correct account/env, then "Command line or programmatic access".
Copy the credentials from one of the options to either command prompt:
```
SET AWS_ACCESS_KEY_ID=<value>
SET AWS_SECRET_ACCESS_KEY=<value>
SET AWS_SESSION_TOKEN=<value>
```
Or %USERPROFILE%\\.aws\\credentials
```
[default]
aws_access_key_id=<value>
aws_secret_access_key=<value>
aws_session_token=<value>
```

## Optional, but useful
Define which AWS profile will be used:
```
C:\Temp>SET AWS_PROFILE=default
```

It's even worth adding this to your permanent user environment settings:
```
C:\Temp>SETX AWS_PROFILE=default
```

## Syncing artefacts to the s3 bucket
This is an optional step for setting up a dev machine, but useful to document here.
Make sure you're syncing from the same environment as the data was extracted in the previous step (ie: Test)
```
C:\Temp>mkdir s3test
C:\Temp>cd s3test

::Sync the source folder to your local machine
C:\Temp\s3test>aws s3 sync s3://ss.subconportal-test . --profile default --delete --exclude "CodeDeploy/*" --exclude "Thumbnails/*" --exclude "Upload/*"
<note: several GB of files>

::Remove everything from dest except CodeDeploy/ and Upload/
C:\Temp\s3test>aws s3 rm s3://ss.subconportal-dev/ --recursive --profile default --exclude "CodeDeploy/*" --exclude "Upload/*"

::Upload the files to dest
C:\Temp\s3test>aws s3 sync . s3://ss.subconportal-dev --profile default --exclude "CodeDeploy/*" --exclude "Thumbnails/*" --exclude "Upload/*"
```

# Development

## Code
Checkout the source code from Github to \<sourcefolder\>

If there are browser issues with the local certificate, you may need to run:
```
C:\Temp>dotnet dev-certs https --trust
```

## Visual Studio 2017
- File/Open, __\<sourcefolder\>/src/SubConPortal.sln__
- Ensure the Startup Project is "SubConPortal.Web"
- Ensure the Debug target is set to "SubConPortal.Web"

## VS Code
- File/Open Folder, __\<sourcefolder\>__
- Modify __\<sourcefolder\>/.vscode/launch.json__ as needed
