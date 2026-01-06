using AirflowDashboard.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AirflowDashboard.Api.Controllers;

/// <summary>
/// Controller for executing Python scripts.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PythonController : ControllerBase
{
    private readonly IPythonExecutionService _pythonExecutionService;
    private readonly ILogger<PythonController> _logger;

    /// <summary>
    /// Initializes a new instance of the PythonController.
    /// </summary>
    /// <param name="pythonExecutionService">The Python execution service.</param>
    /// <param name="logger">The logger instance.</param>
    public PythonController(
        IPythonExecutionService pythonExecutionService,
        ILogger<PythonController> logger)
    {
        _pythonExecutionService = pythonExecutionService;
        _logger = logger;
    }

    /// <summary>
    /// Executes a Python script from the submodule.
    /// </summary>
    /// <param name="scriptName">The name of the Python script to execute (relative to ExternalModels/PythonModel).</param>
    /// <param name="arguments">Optional command-line arguments to pass to the script.</param>
    /// <returns>Result of the Python script execution.</returns>
    [HttpPost("execute")]
    public async Task<IActionResult> ExecuteScript([FromQuery] string scriptName, [FromQuery] string? arguments = null)
    {
        if (string.IsNullOrWhiteSpace(scriptName))
        {
            return BadRequest(new { message = "Script name is required" });
        }

        var scriptPath = $"ExternalModels/PythonModel/{scriptName}";
        
        _logger.LogInformation("Executing Python script: {ScriptPath}", scriptPath);
        
        var result = await _pythonExecutionService.ExecuteScriptAsync(scriptPath, arguments);
        
        return Ok(new
        {
            success = result.Success,
            output = result.Output,
            errorOutput = result.ErrorOutput,
            exitCode = result.ExitCode,
            executionTimeMs = result.ExecutionTimeMs
        });
    }
}

