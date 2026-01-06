namespace AirflowDashboard.Api.Data;

/// <summary>
/// Represents a processed data record from Excel files.
/// </summary>
public class ProcessedDataRecord
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the Excel file that was processed.
    /// </summary>
    public string? ExcelFileName { get; set; }

    /// <summary>
    /// Gets or sets the JSON data extracted from the Excel file.
    /// </summary>
    public string? DataJson { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the data was processed.
    /// </summary>
    public DateTime ProcessedAt { get; set; }

    /// <summary>
    /// Gets or sets the status of the processing operation.
    /// </summary>
    public string? Status { get; set; }

    /// <summary>
    /// Gets or sets any error message if processing failed.
    /// </summary>
    public string? ErrorMessage { get; set; }
}

