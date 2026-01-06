using AirflowDashboard.Api.Services;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace AirflowDashboard.Api.Controllers;

/// <summary>
/// Controller for managing Git submodule operations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SubmoduleController : ControllerBase
{
    private readonly IGitSubmoduleService _gitSubmoduleService;
    private readonly ILogger<SubmoduleController> _logger;

    /// <summary>
    /// Initializes a new instance of the SubmoduleController.
    /// </summary>
    /// <param name="gitSubmoduleService">The Git submodule service.</param>
    /// <param name="logger">The logger instance.</param>
    public SubmoduleController(
        IGitSubmoduleService gitSubmoduleService,
        ILogger<SubmoduleController> logger)
    {
        _gitSubmoduleService = gitSubmoduleService;
        _logger = logger;
    }

    /// <summary>
    /// Updates the Python model submodule to the latest remote changes.
    /// </summary>
    /// <returns>Result of the submodule update operation.</returns>
    [HttpPost("update")]
    public async Task<IActionResult> UpdateSubmodule()
    {
        const string submodulePath = "ExternalModels/PythonModel";
        
        _logger.LogInformation("Updating submodule at path: {SubmodulePath}", submodulePath);
        
        var result = await _gitSubmoduleService.UpdateSubmoduleAsync(submodulePath);
        
        if (result.Success)
        {
            return Ok(new
            {
                success = true,
                message = result.Message,
                exitCode = result.ExitCode
            });
        }

        return BadRequest(new
        {
            success = false,
            message = result.ErrorMessage ?? "Failed to update submodule",
            exitCode = result.ExitCode
        });
    }

    /// <summary>
    /// Gets the current commit hash of the Python model submodule.
    /// </summary>
    /// <returns>The current commit hash.</returns>
    [HttpGet("commit-hash")]
    public async Task<IActionResult> GetCommitHash()
    {
        const string submodulePath = "ExternalModels/PythonModel";
        
        var commitHash = await _gitSubmoduleService.GetCurrentCommitHashAsync(submodulePath);
        
        if (commitHash == null)
        {
            return Ok(new 
            { 
                commitHash = (string?)null,
                initialized = false,
                message = "Submodule not found or not initialized. Please add it using: git submodule add <repository-url> ExternalModels/PythonModel"
            });
        }

        return Ok(new 
        { 
            commitHash,
            initialized = true
        });
    }

    /// <summary>
    /// Gets diagnostic information about the submodule path and environment.
    /// </summary>
    /// <returns>Diagnostic information.</returns>
    [HttpGet("diagnostics")]
    public IActionResult GetDiagnostics()
    {
        const string submodulePath = "ExternalModels/PythonModel";
        var environment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var fullPath = Path.Combine(environment.ContentRootPath, submodulePath);
        
        var diagnostics = new
        {
            contentRootPath = environment.ContentRootPath,
            submodulePath,
            fullPath,
            directoryExists = Directory.Exists(fullPath),
            gitFileExists = System.IO.File.Exists(Path.Combine(fullPath, ".git")),
            gitDirExists = Directory.Exists(Path.Combine(fullPath, ".git")),
            files = Directory.Exists(fullPath) ? Directory.GetFiles(fullPath).Take(5).ToArray() : Array.Empty<string>(),
            directories = Directory.Exists(fullPath) ? Directory.GetDirectories(fullPath).Take(5).ToArray() : Array.Empty<string>()
        };

        return Ok(diagnostics);
    }
}

