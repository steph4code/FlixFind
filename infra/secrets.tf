# Secrets Manager "slots" for keys the API needs. Terraform creates the empty slot only.
# You put the value in by hand (see infra/README.md), so the key never lands in code or in Terraform's state.

resource "aws_secretsmanager_secret" "anthropic_api_key" {
  name                    = "flixfind/anthropic-api-key"
  description             = "Anthropic API key, read by the API as Anthropic__ApiKey"
  recovery_window_in_days = 7 # a deleted secret can be restored for 7 days
}

resource "aws_secretsmanager_secret" "voyage_api_key" {
  name                    = "flixfind/voyage-api-key"
  description             = "Voyage AI API key, read by the API as Voyage__ApiKey"
  recovery_window_in_days = 7
}
