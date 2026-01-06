using AirflowDashboard.Api.Services;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace AirflowDashboard.Api.Controllers;

/// <summary>
/// Controller for executing the complete workflow: update submodule, run Python, process Excel.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class WorkflowController : ControllerBase
{
    private readonly IGitSubmoduleService _gitSubmoduleService;
    private readonly IPythonExecutionService _pythonExecutionService;
    private readonly IDataProcessingService _dataProcessingService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<WorkflowController> _logger;

    /// <summary>
    /// Initializes a new instance of the WorkflowController.
    /// </summary>
    /// <param name="gitSubmoduleService">The Git submodule service.</param>
    /// <param name="pythonExecutionService">The Python execution service.</param>
    /// <param name="dataProcessingService">The data processing service.</param>
    /// <param name="environment">The web host environment.</param>
    /// <param name="logger">The logger instance.</param>
    public WorkflowController(
        IGitSubmoduleService gitSubmoduleService,
        IPythonExecutionService pythonExecutionService,
        IDataProcessingService dataProcessingService,
        IWebHostEnvironment environment,
        ILogger<WorkflowController> logger)
    {
        _gitSubmoduleService = gitSubmoduleService;
        _pythonExecutionService = pythonExecutionService;
        _dataProcessingService = dataProcessingService;
        _environment = environment;
        _logger = logger;
    }

    /// <summary>
    /// Executes the complete workflow: updates submodule, runs Python script, and processes the resulting Excel file.
    /// </summary>
    /// <param name="scriptName">The name of the Python script to execute (default: main.py).</param>
    /// <param name="excelFileName">The name of the Excel file to process (default: output.xlsx).</param>
    /// <returns>Result of the complete workflow execution.</returns>
    [HttpPost("execute")]
    public async Task<IActionResult> ExecuteWorkflow(
        [FromQuery] string? scriptName = "main.py",
        [FromQuery] string? excelFileName = "output.xlsx")
    {
        var actualScriptName = scriptName ?? "main.py";
        var actualExcelFileName = excelFileName ?? "output.xlsx";
        
        var workflowResult = new
        {
            Step1_UpdateSubmodule = new { Success = false, Message = "" },
            Step2_RunPython = new { Success = false, Output = "", ErrorOutput = "", ExecutionTimeMs = 0L },
            Step3_ProcessExcel = new { Success = false, RecordId = 0, ProcessedAt = (DateTime?)null }
        };

        // Step 1: Update submodule
        _logger.LogInformation("Step 1: Updating submodule...");
        const string submodulePath = "ExternalModels/PythonModel";
        var submoduleResult = await _gitSubmoduleService.UpdateSubmoduleAsync(submodulePath);
        var step1Result = new
        {
            Success = submoduleResult.Success,
            Message = submoduleResult.Success ? (submoduleResult.Message ?? "") : (submoduleResult.ErrorMessage ?? "")
        };
        workflowResult = new
        {
            Step1_UpdateSubmodule = step1Result,
            Step2_RunPython = workflowResult.Step2_RunPython,
            Step3_ProcessExcel = workflowResult.Step3_ProcessExcel
        };

        if (!submoduleResult.Success)
        {
            _logger.LogWarning("Submodule update failed, but continuing workflow...");
        }

        // Step 2: Run Python script
        _logger.LogInformation("Step 2: Executing Python script: {ScriptName}", actualScriptName);
        var scriptPath = $"ExternalModels/PythonModel/{actualScriptName}";
        var pythonResult = await _pythonExecutionService.ExecuteScriptAsync(scriptPath);
        var step2Result = new
        {
            Success = pythonResult.Success,
            Output = pythonResult.Output,
            ErrorOutput = pythonResult.ErrorOutput,
            ExecutionTimeMs = pythonResult.ExecutionTimeMs
        };
        workflowResult = new
        {
            Step1_UpdateSubmodule = workflowResult.Step1_UpdateSubmodule,
            Step2_RunPython = step2Result,
            Step3_ProcessExcel = workflowResult.Step3_ProcessExcel
        };

        if (!pythonResult.Success)
        {
            return BadRequest(new
            {
                message = "Python script execution failed",
                workflowResult
            });
        }

        // Step 3: Process Excel file
        _logger.LogInformation("Step 3: Processing Excel file: {ExcelFileName}", actualExcelFileName);
        var excelFilePath = Path.Combine(
            _environment.ContentRootPath,
            "ExternalModels/PythonModel",
            actualExcelFileName);

        if (!System.IO.File.Exists(excelFilePath))
        {
            return BadRequest(new
            {
                message = $"Excel file not found: {actualExcelFileName}",
                workflowResult
            });
        }

        try
        {
            var record = await _dataProcessingService.ProcessAndStoreExcelAsync(excelFilePath);
            var step3Result = new
            {
                Success = true,
                RecordId = record.Id,
                ProcessedAt = (DateTime?)record.ProcessedAt
            };
            workflowResult = new
            {
                Step1_UpdateSubmodule = workflowResult.Step1_UpdateSubmodule,
                Step2_RunPython = workflowResult.Step2_RunPython,
                Step3_ProcessExcel = step3Result
            };

            return Ok(new
            {
                message = "Workflow completed successfully",
                workflowResult
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Excel file in workflow");
            return StatusCode(500, new
            {
                message = "Error processing Excel file",
                error = ex.Message,
                workflowResult
            });
        }
    }
}

