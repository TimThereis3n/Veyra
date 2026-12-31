# Security policy

We support the latest stable Windows x64 release. Until the first stable release, report issues against the current beta. Earlier development builds have no guaranteed support period.

## Private reports

Use the repository's **Security → Report a vulnerability** option when available. If it is unavailable, open a minimal issue asking for a private contact channel. Do not post vulnerability details, proof of concept code or affected user data in that issue. Do not use public pull requests for undisclosed vulnerabilities.

In the private report include the affected version, operating system, steps to reproduce the issue and impact. Use test data. Do not send ADB keys, pairing codes, raw logs, screenshots of personal content, device identifiers or credentials. Coordinate disclosure with the maintainers and allow time for verification and a fix.

请通过仓库的 **Security → Report a vulnerability** 私下报告安全漏洞，注明受影响的版本、操作系统、复现步骤和影响范围。如果该入口不可用，请在公开议题中请求私下联系。请勿公开漏洞细节或提交密钥、配对码、原始日志及个人信息。

## Using Veyra

Only authorize computers and devices you trust. Review a sanitized log before sharing it. For upstream issues affecting unmodified scrcpy, coordinate privately with that project's maintainers. A ZIP checksum verifies file integrity against the published value. It does not authenticate the publisher.
