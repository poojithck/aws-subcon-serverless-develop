from config import *
from troposphere import (GetAtt, ImportValue, Sub, Tags)

vpc_id_import_name = f"{scp_stack_name}-vpcid"
vpc_id_imported = ImportValue(vpc_id_import_name)

private_subnet_a_import_name = f"{scp_stack_name}-private-subnet-a"
private_subnet_a_imported = ImportValue(private_subnet_a_import_name)
private_subnet_a_arn = Sub("arn:aws:ec2:${AWS::Region}:${AWS::AccountId}:subnet/${SubnetId}", SubnetId=private_subnet_a_imported)

private_subnet_b_import_name = f"{scp_stack_name}-private-subnet-b"
private_subnet_b_imported = ImportValue(private_subnet_b_import_name)
private_subnet_b_arn = Sub("arn:aws:ec2:${AWS::Region}:${AWS::AccountId}:subnet/${SubnetId}", SubnetId=private_subnet_b_imported)

private_subnet_c_import_name = f"{scp_stack_name}-private-subnet-c"
private_subnet_c_imported = ImportValue(private_subnet_c_import_name)
private_subnet_c_arn = Sub("arn:aws:ec2:${AWS::Region}:${AWS::AccountId}:subnet/${SubnetId}", SubnetId=private_subnet_c_imported)

