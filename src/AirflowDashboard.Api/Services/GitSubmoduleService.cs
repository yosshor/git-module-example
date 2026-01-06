using System.Diagnostics;
using System.Text;

namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service for managing Git submodule operations.
/// </summary>
public class GitSubmoduleService : IGitSubmoduleService
{
    private readonly ILogger<GitSubmoduleService> _logger;
    private readonly IWebHostEnvironment _environment;

    /// <summary>
    /// Initializes a new instance of the GitSubmoduleService.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    /// <param name="environment">The web host environment.</param>
    public GitSubmoduleService(ILogger<GitSubmoduleService> logger, IWebHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    /// <summary>
    /// Updates the submodule to the latest remote changes.
    /// </summary>
    /// <param name="submodulePath">The relative path to the submodule directory.</param>
    /// <returns>A result object containing success status and output messages.</returns>
    public async Task<SubmoduleUpdateResult> UpdateSubmoduleAsync(string submodulePath)
    {
        // Find the repository root by looking for .git directory
        var repoRoot = FindRepositoryRoot(_environment.ContentRootPath);
        if (repoRoot == null)
        {
            return new SubmoduleUpdateResult
            {
                Success = false,
                ErrorMessage = "Could not find git repository root",
                ExitCode = -1
            };
        }
        
        var fullPath = Path.Combine(repoRoot, submodulePath);
        
        if (!Directory.Exists(fullPath))
        {
            return new SubmoduleUpdateResult
            {
                Success = false,
                ErrorMessage = $"Submodule path does not exist: {fullPath}",
                ExitCode = -1
            };
        }

        try
        {
            // Execute git submodule update --remote --merge
            var processInfo = new ProcessStartInfo("git", "submodule update --remote --merge")
            {
                WorkingDirectory = repoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process == null)
            {
                return new SubmoduleUpdateResult
                {
                    Success = false,
                    ErrorMessage = "Failed to start Git process",
                    ExitCode = -1
                };
            }

            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            // Read output and error streams asynchronously
            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    outputBuilder.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    errorBuilder.AppendLine(e.Data);
            };

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            var output = outputBuilder.ToString();
            var error = errorBuilder.ToString();

            _logger.LogInformation("Git submodule update completed. Exit code: {ExitCode}", process.ExitCode);

            return new SubmoduleUpdateResult
            {
                Success = process.ExitCode == 0,
                Message = output,
                ErrorMessage = string.IsNullOrWhiteSpace(error) ? null : error,
                ExitCode = process.ExitCode
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating submodule at path: {SubmodulePath}", submodulePath);
            return new SubmoduleUpdateResult
            {
                Success = false,
                ErrorMessage = ex.Message,
                ExitCode = -1
            };
        }
    }

    /// <summary>
    /// Gets the current commit hash of the submodule.
    /// </summary>
    /// <param name="submodulePath">The relative path to the submodule directory.</param>
    /// <returns>The current commit hash, or null if not found.</returns>
    public async Task<string?> GetCurrentCommitHashAsync(string submodulePath)
    {
        // Try multiple possible paths:
        // 1. Relative to ContentRootPath (when running from src/AirflowDashboard.Api)
        // 2. Relative to parent directory (going up from src/AirflowDashboard.Api)
        // 3. Absolute path if ContentRootPath is already the repo root
        
        var pathsToTry = new[]
        {
            Path.Combine(_environment.ContentRootPath, submodulePath),
            Path.Combine(_environment.ContentRootPath, "..", "..", submodulePath),
            Path.Combine(_environment.ContentRootPath, "..", submodulePath)
        };

        string? fullPath = null;
        foreach (var path in pathsToTry)
        {
            var normalizedPath = Path.GetFullPath(path);
            if (Directory.Exists(normalizedPath))
            {
                fullPath = normalizedPath;
                break;
            }
        }

        if (fullPath == null)
        {
            _logger.LogWarning(
                "Submodule directory not found. Tried paths: {Paths}. ContentRootPath: {ContentRootPath}",
                string.Join(", ", pathsToTry.Select(p => Path.GetFullPath(p))),
                _environment.ContentRootPath);
            return null;
        }
        
        _logger.LogInformation("Checking submodule at path: {FullPath}", fullPath);

        // Check if .git exists (either as file or directory)
        var gitPath = Path.Combine(fullPath, ".git");
        if (!System.IO.File.Exists(gitPath) && !Directory.Exists(gitPath))
        {
            _logger.LogWarning("Submodule directory exists but is not a git repository: {FullPath}", fullPath);
            return null;
        }

        try
        {
            var processInfo = new ProcessStartInfo("git", "rev-parse HEAD")
            {
                WorkingDirectory = fullPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process == null)
            {
                _logger.LogError("Failed to start git process for path: {FullPath}", fullPath);
                return null;
            }

            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            process.OutputDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    outputBuilder.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (e.Data != null)
                    errorBuilder.AppendLine(e.Data);
            };

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            var output = outputBuilder.ToString().Trim();
            var error = errorBuilder.ToString().Trim();

            if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
            {
                _logger.LogInformation("Successfully retrieved commit hash: {CommitHash}", output);
                return output;
            }

            _logger.LogWarning(
                "Git rev-parse failed. Exit code: {ExitCode}, Output: {Output}, Error: {Error}",
                process.ExitCode,
                output,
                error);

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting commit hash for submodule at path: {SubmodulePath}", submodulePath);
            return null;
        }
    }

    /// <summary>
    /// Finds the git repository root by traversing up the directory tree.
    /// </summary>
    /// <param name="startPath">The starting path to search from.</param>
    /// <returns>The repository root path, or null if not found.</returns>
    private string? FindRepositoryRoot(string startPath)
    {
        var currentPath = Path.GetFullPath(startPath);
        var root = Path.GetPathRoot(currentPath);

        while (currentPath != root)
        {
            var gitPath = Path.Combine(currentPath, ".git");
            if (Directory.Exists(gitPath) || System.IO.File.Exists(gitPath))
            {
                return currentPath;
            }

            var parent = Directory.GetParent(currentPath);
            if (parent == null)
            {
                break;
            }

            currentPath = parent.FullName;
        }

        return null;
    }
}

