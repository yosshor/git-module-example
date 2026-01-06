namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service interface for managing Git submodule operations.
/// </summary>
public interface IGitSubmoduleService
{
    /// <summary>
    /// Updates the submodule to the latest remote changes.
    /// </summary>
    /// <param name="submodulePath">The relative path to the submodule directory.</param>
    /// <returns>A result object containing success status and output messages.</returns>
    Task<SubmoduleUpdateResult> UpdateSubmoduleAsync(string submodulePath);

    /// <summary>
    /// Gets the current commit hash of the submodule.
    /// </summary>
    /// <param name="submodulePath">The relative path to the submodule directory.</param>
    /// <returns>The current commit hash, or null if not found.</returns>
    Task<string?> GetCurrentCommitHashAsync(string submodulePath);
}

/// <summary>
/// Result object for submodule update operations.
/// </summary>
public class SubmoduleUpdateResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the operation was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the output message from the Git command.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error message if the operation failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the exit code from the Git process.
    /// </summary>
    public int ExitCode { get; set; }
}

