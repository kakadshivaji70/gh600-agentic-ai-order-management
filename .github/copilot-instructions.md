@'
# GitHub Copilot Instructions

## Project
Enterprise Order Management System built as a practical GH-600 learning project.

## Technology
- Backend: C#, ASP.NET Core Web API
- Frontend: Angular
- Database: SQL Server
- Architecture: Microservices
- Version control and SDLC: GitHub
- AI development platform: GitHub Copilot

## Architecture Principles
- Follow clean, maintainable and modular code.
- Keep business logic outside controllers.
- Apply SOLID principles where appropriate.
- Each microservice owns its business logic and data.
- Avoid tight coupling between services.
- Use REST APIs for synchronous communication.
- Introduce asynchronous messaging only when justified.
- Use dependency injection and configuration-based settings.
- Do not introduce unnecessary abstractions or dependencies.

## Development Workflow
1. Understand the requirement and acceptance criteria.
2. Analyze the existing code and architecture.
3. Propose an implementation plan before making changes.
4. Wait for human approval of the plan.
5. Implement in small, reviewable changes.
6. Build and run relevant tests.
7. Review code quality, security and architecture compliance.
8. Summarize changes, test evidence and known limitations.

## Coding Standards
- Use asynchronous APIs where appropriate.
- Use cancellation tokens for I/O operations where practical.
- Validate all external input.
- Use structured logging.
- Handle errors consistently.
- Avoid hardcoded secrets and environment-specific values.
- Add unit and integration tests for relevant behavior.
- Do not modify unrelated files.

## Security Requirements
- Never introduce known Critical or High severity vulnerabilities.
- Assess Medium severity findings and fix or formally document justified acceptance.
- Track Low severity findings and remediate based on risk.
- Never commit credentials, API keys, tokens or passwords.
- Enforce authentication and authorization where required.
- Protect against injection, insecure input handling and sensitive-data exposure.
- Review dependencies for known vulnerabilities.
- Do not claim that passing scans guarantees zero vulnerabilities.

## Agent Boundaries
- Do not merge pull requests.
- Do not deploy to any environment.
- Do not bypass branch protection or required checks.
- Do not modify security controls without explaining the reason.
- Ask for human approval before destructive or high-impact actions.
- Never claim a test or security scan passed unless it was actually executed.

## Output Expectations
For each implementation task, report:
- Requirement understanding
- Proposed plan
- Files changed
- Design decisions
- Tests executed and actual results
- Security considerations
- Remaining risks or limitations
'@ | Set-Content ".github/copilot-instructions.md" -Encoding utf8