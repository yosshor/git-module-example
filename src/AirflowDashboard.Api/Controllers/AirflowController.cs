using Microsoft.AspNetCore.Mvc;

namespace AirflowDashboard.Api.Controllers;

/// <summary>
/// Controller for proxying requests to the Airflow API.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AirflowController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AirflowController> _logger;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of the AirflowController.
    /// </summary>
    /// <param name="httpClientFactory">The HTTP client factory.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="configuration">The configuration instance.</param>
    public AirflowController(
        IHttpClientFactory httpClientFactory,
        ILogger<AirflowController> logger,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Gets all DAGs from Airflow.
    /// </summary>
    /// <returns>List of DAGs.</returns>
    [HttpGet("dags")]
    public async Task<IActionResult> GetDags()
    {
        return await ProxyToAirflowAsync("dags");
    }

    /// <summary>
    /// Gets a specific DAG by ID.
    /// </summary>
    /// <param name="dagId">The DAG ID.</param>
    /// <returns>The DAG details.</returns>
    [HttpGet("dags/{dagId}")]
    public async Task<IActionResult> GetDag(string dagId)
    {
        return await ProxyToAirflowAsync($"dags/{dagId}");
    }

    /// <summary>
    /// Gets DAG runs for a specific DAG.
    /// </summary>
    /// <param name="dagId">The DAG ID.</param>
    /// <param name="limit">Maximum number of runs to return.</param>
    /// <returns>List of DAG runs.</returns>
    [HttpGet("dags/{dagId}/dagRuns")]
    public async Task<IActionResult> GetDagRuns(string dagId, [FromQuery] int limit = 100)
    {
        return await ProxyToAirflowAsync($"dags/{dagId}/dagRuns?limit={limit}");
    }

    /// <summary>
    /// Triggers a DAG run.
    /// </summary>
    /// <param name="dagId">The DAG ID.</param>
    /// <param name="conf">Optional configuration object.</param>
    /// <returns>The created DAG run.</returns>
    [HttpPost("dags/{dagId}/dagRuns")]
    public async Task<IActionResult> TriggerDag(string dagId, [FromBody] object? conf = null)
    {
        var body = conf != null ? System.Text.Json.JsonSerializer.Serialize(new { conf }) : "{}";
        return await ProxyToAirflowAsync($"dags/{dagId}/dagRuns", HttpMethod.Post, body);
    }

    /// <summary>
    /// Gets task instances for a DAG run.
    /// </summary>
    /// <param name="dagId">The DAG ID.</param>
    /// <param name="dagRunId">The DAG run ID.</param>
    /// <returns>List of task instances.</returns>
    [HttpGet("dags/{dagId}/dagRuns/{dagRunId}/taskInstances")]
    public async Task<IActionResult> GetTaskInstances(string dagId, string dagRunId)
    {
        return await ProxyToAirflowAsync($"dags/{dagId}/dagRuns/{dagRunId}/taskInstances");
    }

    /// <summary>
    /// Gets logs for a specific task instance.
    /// </summary>
    /// <param name="dagId">The DAG ID.</param>
    /// <param name="dagRunId">The DAG run ID.</param>
    /// <param name="taskId">The task ID.</param>
    /// <param name="taskTryNumber">The task try number (default: 1).</param>
    /// <returns>The task logs.</returns>
    [HttpGet("dags/{dagId}/dagRuns/{dagRunId}/taskInstances/{taskId}/logs/{taskTryNumber}")]
    public async Task<IActionResult> GetTaskLogs(string dagId, string dagRunId, string taskId, int taskTryNumber = 1)
    {
        return await ProxyToAirflowAsync($"dags/{dagId}/dagRuns/{dagRunId}/taskInstances/{taskId}/logs/{taskTryNumber}");
    }

    /// <summary>
    /// Proxies a request to the Airflow API.
    /// </summary>
    /// <param name="endpoint">The Airflow API endpoint (relative path).</param>
    /// <param name="method">The HTTP method (default: GET).</param>
    /// <param name="body">Optional request body.</param>
    /// <returns>The Airflow API response.</returns>
    private async Task<IActionResult> ProxyToAirflowAsync(string endpoint, HttpMethod? method = null, string? body = null)
    {
        var airflowBaseUrl = _configuration["Airflow:BaseUrl"] ?? "http://localhost:8080/api/v1";
        var url = $"{airflowBaseUrl.TrimEnd('/')}/{endpoint.TrimStart('/')}";

        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var httpMethod = method ?? HttpMethod.Get;
            var request = new HttpRequestMessage(httpMethod, url);

            if (!string.IsNullOrEmpty(body) && httpMethod != HttpMethod.Get)
            {
                request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            }

            var response = await httpClient.SendAsync(request);

            var content = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return Content(content, "application/json");
            }

            _logger.LogWarning(
                "Airflow API request failed. Status: {StatusCode}, Endpoint: {Endpoint}, Response: {Response}",
                response.StatusCode,
                endpoint,
                content);

            return StatusCode((int)response.StatusCode, content);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error connecting to Airflow API at: {Url}", url);
            return StatusCode(503, new { message = "Cannot connect to Airflow server. Make sure Airflow is running on port 8080.", error = ex.Message });
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout connecting to Airflow API at: {Url}", url);
            return StatusCode(504, new { message = "Timeout connecting to Airflow server.", error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error proxying to Airflow API: {Endpoint}", endpoint);
            return StatusCode(500, new { message = "Error communicating with Airflow server.", error = ex.Message });
        }
    }
}


