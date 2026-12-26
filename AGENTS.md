# Engineering and documentation standards

- Target .NET 10 and its default C# language version. Keep nullable reference types, compiler warnings as errors and NuGet auditing enabled. Update package lock files with intentional dependency changes.
- Keep examples runnable via the documented entry points. Prefer the BCL and ordinary types over custom frameworks. Introduce abstractions where a real boundary or variation justifies their cost.
- Teach a concrete invariant or contract. Explain a plausible failure, the chosen implementation, its alternatives and the conditions that make it unsuitable. Keep intentionally incorrect examples isolated and label their failure explicitly.
- Use deterministic tests for domain rules and concurrency orchestration. Use a relational provider for relational behavior and Testcontainers for PostgreSQL-specific guarantees. Exercise cancellation, retries, state after failure and races where they matter. Avoid timing-dependent assertions and private implementation assertions.
- Compare equivalent behavior in benchmarks. Put setup outside the measured scope, run in Release, and record runtime, OS, hardware, workload and the command if publishing numbers. Treat a Dry job as an execution check.
- Prefer Microsoft documentation, versioned runtime source, standards and provider documentation for technical claims. Distinguish C# guarantees, documented library contracts and observed implementation details.
- Add new material to its technical area and update root navigation. Keep interview questions grounded in code or production constraints. Label hypothetical case studies and use Mermaid for sequences where timing or ownership matters.
- Use generated local credentials, parameterized database commands and fictional sample data. Keep secrets and employer information out of code, documentation, benchmarks and test artifacts.
- Before committing, run locked restore, Release build, the full test suite and the Markdown link check using the commands in the root README. Record any verification blocked by the environment.
