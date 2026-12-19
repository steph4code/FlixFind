# The default VPC (your private network in AWS) already exists in every account; we only look it up.
data "aws_vpc" "default" {
  default = true
}

data "aws_subnets" "default" {
  filter {
    name   = "vpc-id"
    values = [data.aws_vpc.default.id]
  }
}

# Which parts of the network the database may live in. RDS needs subnets from at least two zones.
resource "aws_db_subnet_group" "main" {
  name       = "flixfind"
  subnet_ids = data.aws_subnets.default.ids
}

# The database's firewall. With no inbound rules, nothing can reach it.
# Later steps add one rule: "the API may connect on port 5432".
resource "aws_security_group" "db" {
  name        = "flixfind-db-sg"
  description = "FlixFind database"
  vpc_id      = data.aws_vpc.default.id
}

# Temporary hole for loading data from your own PC. Off unless you set db_admin_ip.
resource "aws_vpc_security_group_ingress_rule" "db_from_admin" {
  count = var.db_admin_ip == null ? 0 : 1

  security_group_id = aws_security_group.db.id
  description       = "Temporary: load data from my PC"
  cidr_ipv4         = "${var.db_admin_ip}/32"
  from_port         = 5432
  to_port           = 5432
  ip_protocol       = "tcp"
}
