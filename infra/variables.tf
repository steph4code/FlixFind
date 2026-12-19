variable "region" {
  description = "AWS region for everything. Same as the Cognito user pool."
  type        = string
  default     = "us-east-2"
}

variable "db_admin_ip" {
  description = "Your public IP, only while loading data into the database from your PC (for example 203.0.113.7). Leave null the rest of the time."
  type        = string
  default     = null
}

variable "db_backup_retention_days" {
  description = "Days of automatic database backups. 1 works on every plan; raise it (up to 35) if your account allows."
  type        = number
  default     = 1
}

variable "db_deletion_protection" {
  description = "When true, AWS refuses to delete the database. Turn on once your data is loaded."
  type        = bool
  default     = false
}

variable "domain_name" {
  description = "The site's domain. The bare domain serves the website and, under /api, the API."
  type        = string
  default     = "flixfind.com"
}
