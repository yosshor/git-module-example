using AirflowDashboard.Api.Data;

namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service interface for processing and storing data.
/// </summary>
public interface IDataProcessingService
{
    /// <summary>
    /// Processes an Excel file, extracts data, and stores it in the database.
    /// </summary>
    /// <param name="excelFilePath">The path to the Excel file to process.</param>
    /// <returns>The created ProcessedDataRecord.</returns>
    Task<ProcessedDataRecord> ProcessAndStoreExcelAsync(string excelFilePath);
}

