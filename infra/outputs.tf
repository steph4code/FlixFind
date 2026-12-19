output "db_endpoint" {
  description = "Host name of the database (port 5432)."
  value       = aws_db_instance.main.address
}

output "db_connection_string_secret_arn" {
  description = "Secret that holds the full database connection string. The API reads it as ConnectionStrings__FlixFind."
  value       = aws_secretsmanager_secret.db_connection_string.arn
}

output "db_password" {
  description = "Database master password, for psql and pg_restore. Print with: terraform output -raw db_password"
  value       = random_password.db.result
  sensitive   = true
}

output "ecr_repository_url" {
  description = "Where to push the API image."
  value       = aws_ecr_repository.api.repository_url
}

output "anthropic_secret_arn" {
  description = "Secret slot for the Anthropic key."
  value       = aws_secretsmanager_secret.anthropic_api_key.arn
}

output "voyage_secret_arn" {
  description = "Secret slot for the Voyage key."
  value       = aws_secretsmanager_secret.voyage_api_key.arn
}

output "name_servers" {
  description = "Paste these four into your domain registrar as the domain's name servers."
  value       = aws_route53_zone.main.name_servers
}
