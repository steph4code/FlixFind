# Route 53 hosted zone: AWS's phone book for flixfind.com. It answers the question
# "where is flixfind.com?" for the whole internet, once the registrar points to it.
resource "aws_route53_zone" "main" {
  name    = var.domain_name
  comment = "FlixFind"

  lifecycle {
    # A re-created zone gets four new name servers, which would take the site offline until
    # you change them at the registrar again. Terraform must never destroy it by accident.
    prevent_destroy = true
  }
}
