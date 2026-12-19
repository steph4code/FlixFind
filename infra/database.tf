resource "aws_db_instance" "main" {
  identifier     = "flixfind-db"
  engine         = "postgres"
  engine_version = "17" # latest 17.x at creation; AWS applies small updates after that
  instance_class = "db.t4g.micro"

  db_name = "flixfind" # the database inside the server; the app connects to this one

  allocated_storage     = 20
  max_allocated_storage = 100 # storage autoscaling ceiling
  storage_type          = "gp3"
  storage_encrypted     = true

  multi_az = false
  port     = 5432

  # Private unless you set db_admin_ip (a temporary switch for loading data from your PC).
  publicly_accessible = var.db_admin_ip != null

  # Terraform generates the master password (db_credentials.tf). It is not AWS-managed, so it never rotates by itself.
  username = "flixfind"
  password = random_password.db.result

  db_subnet_group_name   = aws_db_subnet_group.main.name
  vpc_security_group_ids = [aws_security_group.db.id]

  backup_retention_period = var.db_backup_retention_days
  backup_window           = "03:10-03:40"
  maintenance_window      = "sun:04:27-sun:04:57"

  auto_minor_version_upgrade   = true
  copy_tags_to_snapshot        = true
  performance_insights_enabled = true

  deletion_protection       = var.db_deletion_protection
  skip_final_snapshot       = false
  final_snapshot_identifier = "flixfind-db-final"

  # Apply changes now, not in the next maintenance window, so the data-loading switch (db_admin_ip) takes effect right away.
  apply_immediately = true

  lifecycle {
    # AWS applies small Postgres updates by itself (auto_minor_version_upgrade); do not fight it.
    ignore_changes = [engine_version]
  }
}
