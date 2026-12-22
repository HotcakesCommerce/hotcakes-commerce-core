using System.ComponentModel;
using ModelContextProtocol.Server;
using Upendo.LocalDevelopmentMcp.Infrastructure;
using Upendo.LocalDevelopmentMcp.Models;
using Upendo.LocalDevelopmentMcp.Validation;

namespace Upendo.LocalDevelopmentMcp.Tools;

[McpServerToolType]
public sealed class ValidationTools(
    ManifestValidator manifests,
    SqlProviderValidator sql,
    SecretScanner secrets,
    BuildCatalogValidator builds,
    ReleaseReadinessService release,
    RepositoryContext repository,
    SafePathPolicy paths,
    OperationAudit audit)
{
    [McpServerTool(Name = "validate_manifest", ReadOnly = true)]
    [Description("Performs deterministic structural checks against a module manifest.")]
    public ValidationReport ValidateManifest(string path) =>
        audit.Execute("validate_manifest", path, approved: true, readOnly: true, () => manifests.Validate(path), ResultClass);

    [McpServerTool(Name = "compare_sql_install_uninstall", ReadOnly = true)]
    [Description("Checks provider tokens and compares visibly created SQL objects with uninstall DROP statements.")]
    public ValidationReport CompareSql(string installPath, string uninstallPath) =>
        audit.Execute("compare_sql_install_uninstall", installPath, approved: true, readOnly: true, () => sql.Compare(installPath, uninstallPath), ResultClass);

    [McpServerTool(Name = "scan_repository_secrets", ReadOnly = true)]
    [Description("Scans approved repository files for unsafe file types and common embedded-secret patterns.")]
    public ValidationReport ScanSecrets() =>
        audit.Execute("scan_repository_secrets", ".", approved: true, readOnly: true, secrets.Scan, ResultClass);

    [McpServerTool(Name = "validate_ai_guidance", ReadOnly = true)]
    [Description("Checks the canonical provider-neutral AI development contract and detects missing or stale references in configured guidance and prompt files without network access.")]
    public ValidationReport ValidateAiGuidance() =>
        audit.Execute("validate_ai_guidance", ".", approved: true, readOnly: true, () => new InstructionConsistencyValidator(repository, paths).Validate(), ResultClass);

    [McpServerTool(Name = "validate_build_catalog", ReadOnly = true)]
    [Description("Checks the effective approved build catalog without executing builds, including names, kinds, paths, project references, npm scripts, executable portability, and unsafe arguments.")]
    public ValidationReport ValidateBuildCatalog() =>
        audit.Execute("validate_build_catalog", ".", approved: true, readOnly: true, builds.Validate, ResultClass);

    [McpServerTool(Name = "release_readiness", ReadOnly = true)]
    [Description("Combines secret, manifest, and SQL checks into a release-readiness report.")]
    public ReleaseReadinessReport ReleaseReadiness(string? manifestPath = null, string? installSqlPath = null, string? uninstallSqlPath = null) =>
        audit.Execute("release_readiness", ".", approved: true, readOnly: true, () => release.Evaluate(manifestPath, installSqlPath, uninstallSqlPath), result => result.Ready ? "ready" : "not_ready");

    private static string ResultClass(ValidationReport report) => report.Success ? "valid" : "validation_failed";
}
