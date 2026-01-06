using System.Diagnostics;
using System.Text;

namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service for executing Python scripts.
/// </summary>
public class PythonExecutionService : IPythonExecutionService
{
    private readonly ILogger<PythonExecutionService> _logger;
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of the PythonExecutionService.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    /// <param name="environment">The web host environment.</param>
    /// <param name="configuration">The configuration instance.</param>
    public PythonExecutionService(
        ILogger<PythonExecutionService> logger,
        IWebHostEnvironment environment,
        IConfiguration configuration)
    {
        _logger = logger;
        _environment = environment;
        _configuration = configuration;
    }

    /// <summary>
    /// Executes a Python script from the specified path.
    /// </summary>
    /// <param name="scriptPath">The relative path to the Python script.</param>
    /// <param name="arguments">Optional command-line arguments to pass to the script.</param>
    /// <returns>A result object containing execution status and output.</returns>
    public async Task<PythonExecutionResult> ExecuteScriptAsync(string scriptPath, string? arguments = null)
    {
        var fullScriptPath = Path.Combine(_environment.ContentRootPath, scriptPath);
        
        if (!File.Exists(fullScriptPath))
        {
            return new PythonExecutionResult
            {
                Success = false,
                ErrorOutput = $"Python script not found: {scriptPath}",
                ExitCode = -1
            };
        }

        // Get Python executable path from configuration or use default
        var pythonExecutable = _configuration["Python:ExecutablePath"] ?? "python";
        
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var processInfo = new ProcessStartInfo(pythonExecutable, $"\"{fullScriptPath}\" {arguments ?? string.Empty}")
            {
                WorkingDirectory = Path.GetDirectoryName(fullScriptPath),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process == null)
            {
                return new PythonExecutionResult
                {
                    Success = false,
                    ErrorOutput = "Failed to start Python process",
                    ExitCode = -1,
                    ExecutionTimeMs = stopwatch.ElapsedMilliseconds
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
            stopwatch.Stop();

            var output = outputBuilder.ToString();
            var error = errorBuilder.ToString();

            _logger.LogInformation(
                "Python script execution completed. Exit code: {ExitCode}, Time: {Time}ms",
                process.ExitCode,
                stopwatch.ElapsedMilliseconds);

            return new PythonExecutionResult
            {
                Success = process.ExitCode == 0,
                Output = output,
                ErrorOutput = error,
                ExitCode = process.ExitCode,
                ExecutionTimeMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, "Error executing Python script: {ScriptPath}", scriptPath);
            return new PythonExecutionResult
            {
                Success = false,
                ErrorOutput = ex.Message,
                ExitCode = -1,
                ExecutionTimeMs = stopwatch.ElapsedMilliseconds
            };
        }
    }
}

