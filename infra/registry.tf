# ECR: the private shelf where built API container images are stored before ECS runs them.
resource "aws_ecr_repository" "api" {
  name = "flixfind-api"

  # Each version gets its own tag (for example the git commit), and a tag can never be overwritten.
  image_tag_mutability = "IMMUTABLE"

  image_scanning_configuration {
    scan_on_push = true # checks every new image for known security holes
  }

  encryption_configuration {
    encryption_type = "AES256"
  }
}

# Old images cost storage money, so keep only the newest 10.
resource "aws_ecr_lifecycle_policy" "api" {
  repository = aws_ecr_repository.api.name

  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the 10 newest images"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 10
      }
      action = { type = "expire" }
    }]
  })
}
