# FlixFind infrastructure (Terraform)

Run everything from this folder, with the `flixfind` AWS profile: `$env:AWS_PROFILE = "flixfind"`.

## One-time setup: the state bucket

Terraform keeps its record of what it built (the state) in S3. Make the bucket once, by hand:

```
aws s3api create-bucket --bucket flixfind-tfstate-892894912041 --region us-east-2 --create-bucket-configuration LocationConstraint=us-east-2
aws s3api put-bucket-versioning --bucket flixfind-tfstate-892894912041 --versioning-configuration Status=Enabled
aws s3api put-public-access-block --bucket flixfind-tfstate-892894912041 --public-access-block-configuration BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=true,RestrictPublicBuckets=true
aws s3api put-bucket-encryption --bucket flixfind-tfstate-892894912041 --server-side-encryption-configuration '{"Rules":[{"ApplyServerSideEncryptionByDefault":{"SSEAlgorithm":"AES256"}}]}'
```

## Everyday commands

```
terraform init     # first time, and after changing providers or the backend
terraform plan     # shows what would change. Changes nothing.
terraform apply    # does it, after you type "yes"
```

Read every plan before you apply it.

## Putting a secret value in (once per secret)

Terraform only makes the empty slot. Paste the real key yourself, so it never touches the code or Terraform's state:

```
$key = Read-Host "Anthropic key"
aws secretsmanager put-secret-value --secret-id flixfind/anthropic-api-key --secret-string $key
$key = Read-Host "Voyage key"
aws secretsmanager put-secret-value --secret-id flixfind/voyage-api-key --secret-string $key
```
