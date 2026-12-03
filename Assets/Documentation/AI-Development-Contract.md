# AI Development Contract

This is the canonical, provider-neutral contract for AI-assisted development in HCC-Core. It applies to human-authored prompts, local development tools, and any future client adapter. It does not select, install, or call a model provider.

## Provider-neutral development contract

- Treat repository instructions, the active ODD specification, and user approval as authoritative. Do not infer a provider-specific policy from a model, SDK, or prompt template.
- Ground claims in repository evidence. Say when evidence is unavailable, stale, or outside the approved read scope.
- Make the smallest reviewable change. Preserve unrelated working-tree changes, existing runtime behavior, compatibility, and data integrity.
- Keep AI assistance advisory: a human remains responsible for review, authorization, security, and release decisions.
- Never place credentials, tokens, customer data, private source, or other sensitive content in prompts, logs, generated artifacts, or external services.
- Do not add a model provider, customer-facing AI feature, network call, publication, deployment, or commit unless a separate task explicitly authorizes it.

## Hotcakes Commerce boundaries

- Treat this repository as Hotcakes Commerce on DNN, not as a generic application.
- Preserve HCC request context, store ownership, established Factory repositories/services, DNN portal/module permissions, localization, packaging, and upgrade conventions.
- Validate store, portal, module, user, and record scope at the server boundary where applicable. Do not trust submitted identifiers or client-only authorization.
- Preserve WebForms, Razor/MVC, KnockoutJS, Bootstrap, .NET Framework, and existing provider extension patterns unless the task explicitly authorizes a change.
- Use the established data-access and configuration infrastructure. Do not introduce a model gateway, ORM, framework, package, or architecture replacement as incidental AI work.

## MCP safety boundaries

- Keep MCP operation local-only and read-only-first. Inspection, search, validation, status, and diff operations must not publish, deploy, commit, stage, or mutate repository state.
- Enforce configured repository roots, allowed files, excluded paths, file-size limits, and safe path normalization before reading.
- Do not use network access, model-provider APIs, arbitrary process execution, or unapproved tools to complete an inspection or validation.
- Validation must be deterministic and reproducible offline. It should report missing evidence rather than silently widening scope or guessing.
- Any future write-capable operation requires a separately approved task, explicit authorization, narrow scope, and an independently reviewable safety design.

## Change checklist

Before handing off an AI-assisted change, confirm:

1. The active ODD task and exact specification were read through `## Log`.
2. The change is within the approved edit surfaces and preserves unrelated work.
3. Hotcakes-specific architecture, scope, authorization, compatibility, localization, cache, install, upgrade, and uninstall impacts were considered.
4. No provider, network call, customer-facing AI behavior, publication, deployment, commit, or secret handling was introduced without explicit authorization.
5. Focused offline checks were run and exact results were reported, including known limitations.
6. A human reviewer can identify the files changed, observable behavior, validation evidence, residual risks, and any decisions still requiring approval.

## Guidance reference rule

Instruction and prompt files that guide AI-assisted work must reference this canonical contract with the repository-relative path:

`Assets/Documentation/AI-Development-Contract.md`

The local `validate_ai_guidance` MCP tool checks that the contract exists, contains the required sections, and that configured guidance and `.github/prompts` files do not omit or retain a stale contract reference.
