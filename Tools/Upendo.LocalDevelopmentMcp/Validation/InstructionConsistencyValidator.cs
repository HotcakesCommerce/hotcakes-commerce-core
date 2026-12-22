using Upendo.LocalDevelopmentMcp.Infrastructure;
using Upendo.LocalDevelopmentMcp.Models;

namespace Upendo.LocalDevelopmentMcp.Validation;

/// <summary>
/// Validates local AI guidance against the repository's canonical contract.
/// This intentionally performs only local file reads and does not resolve providers or networks.
/// </summary>
public sealed class InstructionConsistencyValidator(RepositoryContext repository, SafePathPolicy paths)
{
    private const string ContractPath = "Assets/Documentation/AI-Development-Contract.md";
    private const string ContractReference = "Assets/Documentation/AI-Development-Contract.md";
    private static readonly string[] RequiredContractSections =
    [
        "## Provider-neutral development contract",
        "## Hotcakes Commerce boundaries",
        "## MCP safety boundaries",
        "## Change checklist"
    ];

    public ValidationReport Validate()
    {
        var findings = new List<ValidationFinding>();
        var contract = ReadContract(findings);
        if (contract is not null)
        {
            foreach (var section in RequiredContractSections)
            {
                if (!contract.Contains(section, StringComparison.Ordinal))
                    findings.Add(new("error", "AI_CONTRACT_SECTION", ContractPath, null, $"Canonical contract is missing required section '{section}'."));
            }
        }

        foreach (var relativePath in GuidanceFiles())
            ValidateGuidanceFile(relativePath, findings);

        return new ValidationReport("ai-guidance", findings.All(x => x.Severity != "error"), findings);
    }

    private string? ReadContract(List<ValidationFinding> findings)
    {
        try
        {
            var fullPath = paths.ResolveReadablePath(ContractPath);
            return File.ReadAllText(fullPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            findings.Add(new("error", "AI_CONTRACT_MISSING", ContractPath, null, $"Canonical AI development contract could not be read: {exception.Message}"));
            return null;
        }
    }

    private IEnumerable<string> GuidanceFiles()
    {
        foreach (var file in repository.Options.StandardsFiles)
            yield return file;

        var promptsRoot = Path.Combine(repository.Root, ".github", "prompts");
        if (Directory.Exists(promptsRoot))
        {
            foreach (var file in Directory.EnumerateFiles(promptsRoot, "*.md", SearchOption.AllDirectories))
                yield return paths.ToRelativePath(file);
        }
    }

    private void ValidateGuidanceFile(string relativePath, List<ValidationFinding> findings)
    {
        string text;
        try
        {
            text = File.ReadAllText(paths.ResolveReadablePath(relativePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            findings.Add(new("error", "AI_GUIDANCE_MISSING", relativePath, null, $"Configured AI guidance file could not be read: {exception.Message}"));
            return;
        }

        if (text.Contains("AI-Development-Contract.md", StringComparison.Ordinal) &&
            !text.Contains(ContractReference, StringComparison.Ordinal))
        {
            findings.Add(new("error", "AI_GUIDANCE_STALE_REFERENCE", relativePath, null, $"AI contract reference is stale; use '{ContractReference}'."));
        }
        else if (!text.Contains(ContractReference, StringComparison.Ordinal))
        {
            findings.Add(new("error", "AI_GUIDANCE_REFERENCE_MISSING", relativePath, null, $"Guidance must reference the canonical contract '{ContractReference}'."));
        }
    }
}
