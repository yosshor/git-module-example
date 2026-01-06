using AirflowDashboard.Api.Data;
using System.Text.Json;

namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service for processing and storing data in the database.
/// </summary>
public class DataProcessingService : IDataProcessingService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IExcelProcessingService _excelProcessingService;
    private readonly ILogger<DataProcessingService> _logger;

    /// <summary>
    /// Initializes a new instance of the DataProcessingService.
    /// </summary>
    /// <param name="dbContext">The database context.</param>
    /// <param name="excelProcessingService">The Excel processing service.</param>
    /// <param name="logger">The logger instance.</param>
    public DataProcessingService(
        ApplicationDbContext dbContext,
        IExcelProcessingService excelProcessingService,
        ILogger<DataProcessingService> logger)
    {
        _dbContext = dbContext;
        _excelProcessingService = excelProcessingService;
        _logger = logger;
    }

    /// <summary>
    /// Processes an Excel file, extracts data, and stores it in the database.
    /// </summary>
    /// <param name="excelFilePath">The path to the Excel file to process.</param>
    /// <returns>The created ProcessedDataRecord.</returns>
    public async Task<ProcessedDataRecord> ProcessAndStoreExcelAsync(string excelFilePath)
    {
        try
        {
            // Read Excel data
            var excelData = await _excelProcessingService.ReadExcelFileAsync(excelFilePath);
            
            // Convert to JSON
            var dataJson = JsonSerializer.Serialize(excelData, new JsonSerializerOptions
            {
                WriteIndented = false
            });

            // Create database record
            var record = new ProcessedDataRecord
            {
                ExcelFileName = Path.GetFileName(excelFilePath),
                DataJson = dataJson,
                ProcessedAt = DateTime.UtcNow,
                Status = "Success",
                ErrorMessage = null
            };

            _dbContext.ProcessedDataRecords.Add(record);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation(
                "Successfully processed and stored Excel file: {FileName}, Records: {RecordCount}",
                record.ExcelFileName,
                excelData.Count);

            return record;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Excel file: {FilePath}", excelFilePath);

            // Store error record
            var errorRecord = new ProcessedDataRecord
            {
                ExcelFileName = Path.GetFileName(excelFilePath),
                DataJson = null,
                ProcessedAt = DateTime.UtcNow,
                Status = "Error",
                ErrorMessage = ex.Message
            };

            _dbContext.ProcessedDataRecords.Add(errorRecord);
            await _dbContext.SaveChangesAsync();

            throw;
        }
    }
}

