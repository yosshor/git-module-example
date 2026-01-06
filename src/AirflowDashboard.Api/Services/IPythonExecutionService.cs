namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service interface for executing Python scripts.
/// </summary>
public interface IPythonExecutionService
{
    /// <summary>
    /// Executes a Python script from the specified path.
    /// </summary>
    /// <param name="scriptPath">The relative path to the Python script.</param>
    /// <param name="arguments">Optional command-line arguments to pass to the script.</param>
    /// <returns>A result object containing execution status and output.</returns>
    Task<PythonExecutionResult> ExecuteScriptAsync(string scriptPath, string? arguments = null);
}

/// <summary>
    /// Result object for Python script execution.
    /// </summary>
public class PythonExecutionResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the execution was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the standard output from the Python script.
    /// </summary>
    public string Output { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error output from the Python script.
    /// </summary>
    public string ErrorOutput { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the exit code from the Python process.
    /// </summary>
    public int ExitCode { get; set; }

    /// <summary>
    /// Gets or sets the execution time in milliseconds.
    /// </summary>
    public long ExecutionTimeMs { get; set; }
}

