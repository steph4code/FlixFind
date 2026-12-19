# The database master password. Terraform makes it, so it can also write it into the connection string below.
# No special characters, so it can sit inside a connection string without escaping.
resource "random_password" "db" {
  length  = 32
  special = false
}

# The API reads this whole line as ConnectionStrings__FlixFind. ECS fills it in when a container starts.
resource "aws_secretsmanager_secret" "db_connection_string" {
  name                    = "flixfind/db-connection-string"
  description             = "Full Npgsql connection string for the FlixFind database"
  recovery_window_in_days = 7
}

resource "aws_secretsmanager_secret_version" "db_connection_string" {
  secret_id = aws_secretsmanager_secret.db_connection_string.id

  # SSL Mode=Require encrypts the connection. Trust Server Certificate skips checking the server's identity,
  # which is the usual setting for RDS from inside your own network.
  secret_string = join(";", [
    "Host=${aws_db_instance.main.address}",
    "Port=${aws_db_instance.main.port}",
    "Database=${aws_db_instance.main.db_name}",
    "Username=${aws_db_instance.main.username}",
    "Password=${random_password.db.result}",
    "SSL Mode=Require",
    "Trust Server Certificate=true",
  ])
}
