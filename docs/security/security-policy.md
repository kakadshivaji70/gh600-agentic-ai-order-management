@'
# Security Policy

## 1. Objective
Prevent the introduction of security vulnerabilities and ensure identified
risks are assessed and addressed throughout development.

## 2. Vulnerability Severity Policy

| Severity | Required action |
|---|---|
| Critical | Fix before merge or release |
| High | Fix before merge or release |
| Medium | Fix or document justified risk acceptance before merge |
| Low | Track and remediate based on risk |

No known Critical or High severity vulnerability may be knowingly left
unresolved in a change being merged or released.

## 3. Secure Development Requirements
- Never commit secrets or credentials.
- Validate and sanitize external input.
- Apply authentication and authorization.
- Prevent SQL injection and other injection attacks.
- Protect sensitive information in logs and API responses.
- Use secure configuration and secret management.
- Keep dependencies updated.
- Follow least-privilege access.

## 4. Security Validation
Use available controls such as:
- GitHub CodeQL
- Dependabot alerts and security updates
- GitHub Secret Scanning, where available
- .NET dependency vulnerability checks
- Automated security checks in GitHub Actions
- Manual security review

Feature availability depends on repository visibility and GitHub plan.

## 5. Agent Security Boundaries
- Copilot must not introduce hardcoded secrets.
- Generated code must be reviewed and tested.
- Agents must not disable security checks to make a build pass.
- Security findings must not be silently ignored.
- High-impact security changes require human review.

## 6. Release Gate
Before release:
- Review available security scan results.
- Resolve Critical and High findings.
- Resolve or formally accept Medium findings.
- Review dependency risks.
- Verify authentication, authorization and input validation.

Passing automated scans does not prove that an application is vulnerability-free.
'@ | Set-Content "docs/security/security-policy.md" -Encoding utf8