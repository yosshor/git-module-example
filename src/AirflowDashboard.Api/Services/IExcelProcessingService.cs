namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service interface for processing Excel files.
/// </summary>
public interface IExcelProcessingService
{
    /// <summary>
    /// Reads data from an Excel file and converts it to a list of dictionaries.
    /// </summary>
    /// <param name="filePath">The path to the Excel file.</param>
    /// <param name="sheetName">Optional sheet name. If null, reads the first sheet.</param>
    /// <returns>A list of dictionaries representing rows, where keys are column names.</returns>
    Task<List<Dictionary<string, object?>>> ReadExcelFileAsync(string filePath, string? sheetName = null);
}

