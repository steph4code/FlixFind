terraform {
  required_version = ">= 1.10"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.0"
    }
  }

  # Terraform's memory of what it built ("state") lives in S3, not on your PC.
  # Create this bucket once by hand first: see infra/README.md. A backend block cannot use variables.
  backend "s3" {
    bucket       = "flixfind-tfstate-892894912041"
    key          = "flixfind/terraform.tfstate"
    region       = "us-east-2"
    encrypt      = true
    use_lockfile = true # blocks two runs at once, with no extra table needed
  }
}

provider "aws" {
  region = var.region

  default_tags {
    tags = {
      Project   = "flixfind"
      ManagedBy = "terraform"
    }
  }
}
