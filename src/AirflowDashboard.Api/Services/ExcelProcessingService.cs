using MiniExcelLibs;
using System.Text.Json;

namespace AirflowDashboard.Api.Services;

/// <summary>
/// Service for processing Excel files using MiniExcel library.
/// </summary>
public class ExcelProcessingService : IExcelProcessingService
{
    private readonly ILogger<ExcelProcessingService> _logger;

    /// <summary>
    /// Initializes a new instance of the ExcelProcessingService.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    public ExcelProcessingService(ILogger<ExcelProcessingService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reads data from an Excel file and converts it to a list of dictionaries.
    /// </summary>
    /// <param name="filePath">The path to the Excel file.</param>
    /// <param name="sheetName">Optional sheet name. If null, reads the first sheet.</param>
    /// <returns>A list of dictionaries representing rows, where keys are column names.</returns>
    public async Task<List<Dictionary<string, object?>>> ReadExcelFileAsync(string filePath, string? sheetName = null)
    {
        if (!File.Exists(filePath))
        {
            _logger.LogWarning("Excel file not found: {FilePath}", filePath);
            return new List<Dictionary<string, object?>>();
        }

        try
        {
            var rows = new List<Dictionary<string, object?>>();
            
            // Read Excel file using MiniExcel
            var query = sheetName == null
                ? MiniExcel.Query(filePath)
                : MiniExcel.Query(filePath, sheetName: sheetName);

            var rowList = query.ToList();
            
            if (rowList.Count == 0)
            {
                return rows;
            }

            // Get header row (first row)
            var firstRow = rowList[0] as IDictionary<string, object>;
            if (firstRow == null)
            {
                _logger.LogWarning("Excel file has no header row: {FilePath}", filePath);
                return rows;
            }

            var headers = firstRow.Keys.ToList();

            // Process data rows (skip first row as it's the header)
            for (int i = 1; i < rowList.Count; i++)
            {
                var row = rowList[i] as IDictionary<string, object>;
                if (row == null)
                    continue;

                var rowDict = new Dictionary<string, object?>();
                foreach (var header in headers)
                {
                    row.TryGetValue(header, out var value);
                    rowDict[header] = value;
                }
                rows.Add(rowDict);
            }

            _logger.LogInformation($"Successfully read {rows.Count} rows from Excel file: {filePath}");
            return await Task.FromResult(rows);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading Excel file: {FilePath}", filePath);
            throw;
        }
    }
}

