---
description: Write failing tests for a spec task. Use when asked to write tests for a task.
disable-model-invocation: true
argument-hint: [spec file and task number]
---
Write tests for: $ARGUMENTS

- Read the Tests section of the spec. Write exactly one test per listed case.
- Do not add extra cases. If you think a case is missing, list it at the end as a suggestion.
- Do not write the real implementation. Only add empty classes or method signatures so the tests compile.
- Use xUnit. Use WebApplicationFactory for API tests.
- Name tests: Method_Condition_ExpectedResult.
- Run dotnet test and confirm the new tests fail for the right reason.