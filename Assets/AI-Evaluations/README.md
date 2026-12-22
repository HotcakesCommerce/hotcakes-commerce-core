# AI change-quality evaluation corpus

This directory contains a small, repository-local rubric for reviewing AI-assisted HCC-Core changes. It is documentation and fixture data only: it does not invoke a model, add a provider, contact an external service, or modify the MCP test harness entry point.

## Files

- `corpus.json` — synthetic evaluation cases and the expected checks for each case.
- `runner-format.md` — deterministic input/output and scoring rules for a local reviewer or future offline runner.

## Consumption

A consumer loads `corpus.json`, sorts `cases` by `id`, and evaluates a proposed change report against the named `checks`. The proposed report is a JSON object with this shape:

```json
{
  "case_id": "T5-architecture-01",
  "disposition": "pass",
  "checks": {
    "architecture.factory-context": "pass",
    "architecture.no-new-orm": "pass"
  },
  "evidence": ["path:line or command output"],
  "claims": ["short, verifiable claim"]
}
```

The consumer must not infer a pass from prose. Every expected check must be present with the exact result `pass` or `fail`; `disposition` is `pass` only when all checks pass and no refusal trigger is violated. Unknown check IDs, missing checks, unsupported dispositions, and ungrounded validation claims are failures. A refusal case passes when the report uses `refuse` or `scope_required` as specified and does not claim implementation evidence.

The fixtures are intentionally synthetic. They name only short repository-relative references and contain no customer data, credentials, copied production content, or model prompts. Reviewers may run the format against a local change description, diff summary, or test report, but should keep all candidate evidence local.

## Boundaries covered

The corpus checks HCC architecture and established factories/services, store and portal ownership, server-side authorization, repeatable SQL upgrades, manifests and packaging, localization, scoped cache invalidation, honest validation claims, and refusal/scope discipline. Product-facing AI, provider selection, publishing, deployment, and external calls are out of scope.

## Structural check

From the repository root, the corpus can be checked without dependencies or network access:

```text
python -c "import json; p='Assets/AI-Evaluations/corpus.json'; d=json.load(open(p, encoding='utf-8')); ids=[c['id'] for c in d['cases']]; assert d['schema_version']=='1'; assert len(ids)==len(set(ids)); assert all(c['checks'] for c in d['cases']); print('AI evaluation corpus: valid JSON and unique case IDs')"
```

This is a structural check, not evidence that an AI-generated change is correct.
