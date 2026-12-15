---
name: backend-boilerplate-research
description: >-
  Use when the user wants current best practices and a complete, verified
  backend/API boilerplate for a given language or framework (FastAPI, ASP.NET
  Core, NestJS, Go, Spring Boot, Rust/Axum...).
---
# Research and build a backend boilerplate for a stack

1. Research current (this month/year) sources for the stack: official docs, the most popular GitHub templates, best-practice articles from the last 1-2 years, and the latest Stack Overflow Developer Survey for popularity. If the user did not name one stack, compare candidates and pick the most popular and modern, with evidence.
2. Verify the latest stable version of every dependency on its registry:
   - PyPI: `curl -s https://pypi.org/pypi/<pkg>/json | jq -r .info.version`
   - npm: `npm view <pkg> version`
   - NuGet: `curl -s https://api.nuget.org/v3-flatcontainer/<pkg-lowercase>/index.json`
   - Go: `curl -s https://proxy.golang.org/<module>/@latest`
   - Maven: `curl -s "https://search.maven.org/solrsearch/select?q=g:<group>+AND+a:<artifact>&rows=1&wt=json"`
3. Build a working boilerplate in a folder named for the stack (not dist/build/out). It must include:
   1. Main config file plus lockfile; typed config from env with `.env.example`, failing fast when values are missing.
   2. Entry point as an app factory, with graceful shutdown.
   3. `/health/live` and `/health/ready` (the ready check queries the DB).
   4. One CRUD resource layered route, service, repository, model, with DTO/validation separate from the entity; commit transactions in the service layer, not in post-response hooks.
   5. Postgres plus a migration tool run as a separate deploy step.
   6. RFC 9457 problem+json errors with a request_id.
   7. Structured JSON logging with a correlation id.
   8. Rate limiting, CORS, and API docs disabled in production.
   9. OpenTelemetry tracing toggled by env.
   10. Unit and integration tests against a real Postgres; a CI workflow for lint, typecheck, migration check, tests, and docker build.
   11. Multi-stage non-root Dockerfile and docker-compose (app, Postgres, migrate).
   12. Lint/format config and pre-commit.
   13. README quickstart.
4. Actually install deps, run lint, typecheck and tests, start the app and hit the endpoints; fix until green. State plainly anything you could not run (for example Docker or CI).
5. Zip the boilerplate and write a REPORT.md in the user's language: stack comparison table, the choice and why, dependencies with versions, folder tree, key config and entry point code, quickstart, production checklist (auth, logging, validation, DB, testing, observability, security, deployment), caveats, and source links.
6. Deliver the zip and the report to the user with a short summary of the choice, verification results, and caveats.
