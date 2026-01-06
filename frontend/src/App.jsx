import React, { useState, useEffect } from 'react'
import axios from 'axios'
import './App.css'

const API_BASE_URL = 'http://localhost:5000/api'

function App() {
  const [submoduleStatus, setSubmoduleStatus] = useState(null)
  const [commitHash, setCommitHash] = useState(null)
  const [workflowResult, setWorkflowResult] = useState(null)
  const [processedData, setProcessedData] = useState([])
  const [airflowDags, setAirflowDags] = useState([])
  const [airflowDagRuns, setAirflowDagRuns] = useState([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState(null)

  useEffect(() => {
    fetchCommitHash()
    fetchProcessedData()
    fetchAirflowDags()
  }, [])

  /**
   * Fetches the current commit hash of the submodule.
   */
  const fetchCommitHash = async () => {
    try {
      const response = await axios.get(`${API_BASE_URL}/submodule/commit-hash`)
      setCommitHash(response.data.commitHash || null)
    } catch (err) {
      // Handle any errors gracefully
      setCommitHash(null)
      console.error('Error fetching commit hash:', err)
    }
  }

  /**
   * Fetches processed data records from the database.
   */
  const fetchProcessedData = async () => {
    try {
      const response = await axios.get(`${API_BASE_URL}/data`)
      setProcessedData(response.data.records || [])
    } catch (err) {
      console.error('Error fetching processed data:', err)
      setError(err.message)
    }
  }

  /**
   * Fetches DAGs from the Airflow server.
   */
  const fetchAirflowDags = async () => {
    try {
      const response = await axios.get(`${API_BASE_URL}/airflow/dags`)
      if (response.data.dags) {
        setAirflowDags(response.data.dags)
        // Fetch DAG runs for the first few DAGs
        if (response.data.dags.length > 0) {
          const firstDagId = response.data.dags[0].dag_id
          await fetchAirflowDagRuns(firstDagId)
        }
      }
    } catch (err) {
      // Airflow might not be running - this is okay
      console.log('Airflow server not available:', err.message)
      setAirflowDags([])
    }
  }

  /**
   * Fetches DAG runs for a specific DAG.
   */
  const fetchAirflowDagRuns = async (dagId) => {
    try {
      const response = await axios.get(`${API_BASE_URL}/airflow/dags/${dagId}/dagRuns?limit=10`)
      if (response.data.dag_runs) {
        setAirflowDagRuns(response.data.dag_runs)
      }
    } catch (err) {
      console.error('Error fetching DAG runs:', err)
      setAirflowDagRuns([])
    }
  }

  /**
   * Updates the Git submodule to the latest remote changes.
   */
  const handleUpdateSubmodule = async () => {
    setLoading(true)
    setError(null)
    setSubmoduleStatus(null)
    try {
      const response = await axios.post(`${API_BASE_URL}/submodule/update`)
      setSubmoduleStatus(response.data)
      await fetchCommitHash()
    } catch (err) {
      const errorMessage = err.response?.data?.message || err.message
      setError(errorMessage)
      // Also set status to show the error
      setSubmoduleStatus({
        success: false,
        message: errorMessage
      })
    } finally {
      setLoading(false)
    }
  }

  /**
   * Executes the complete workflow: update submodule, run Python, process Excel.
   */
  const handleExecuteWorkflow = async () => {
    setLoading(true)
    setError(null)
    setWorkflowResult(null)
    try {
      const response = await axios.post(`${API_BASE_URL}/workflow/execute`)
      setWorkflowResult(response.data)
      await fetchProcessedData()
    } catch (err) {
      setError(err.response?.data?.message || err.message)
      if (err.response?.data?.workflowResult) {
        setWorkflowResult(err.response.data)
      }
    } finally {
      setLoading(false)
    }
  }

  /**
   * Gets the color class for a DAG run state.
   */
  const getStateColor = (state) => {
    switch (state?.toLowerCase()) {
      case 'success':
        return 'success'
      case 'failed':
      case 'upstream_failed':
        return 'error'
      case 'running':
      case 'queued':
        return 'warning'
      default:
        return 'warning'
    }
  }

  return (
    <div className="app">
      <header className="app-header">
        <h1>Airflow Dashboard</h1>
        <p>Python Model Integration & Data Processing</p>
      </header>

      <main className="app-main">
        <section className="card">
          <h2>Git Submodule Management</h2>
          <div className="info-group">
            <div className="info-item">
              <label>Current Commit Hash:</label>
              <code>{commitHash ? commitHash.substring(0, 8) : 'Submodule not initialized'}</code>
            </div>
            {!commitHash && (
              <div className="info-message">
                <p>⚠️ The submodule has not been initialized yet. Please add it using:</p>
                <code className="code-block">git submodule add &lt;repository-url&gt; ExternalModels/PythonModel</code>
              </div>
            )}
          </div>
          <button 
            onClick={handleUpdateSubmodule} 
            disabled={loading}
            className="btn btn-primary"
          >
            {loading ? 'Updating...' : 'Update Submodule'}
          </button>
          {submoduleStatus && (
            <div className={`status-message ${submoduleStatus.success ? 'success' : 'error'}`}>
              {submoduleStatus.message}
            </div>
          )}
        </section>

        <section className="card">
          <h2>Workflow Execution</h2>
          <p className="description">
            Execute the complete workflow: Update submodule → Run Python script → Process Excel → Store in database
          </p>
          <button 
            onClick={handleExecuteWorkflow} 
            disabled={loading}
            className="btn btn-primary btn-large"
          >
            {loading ? 'Executing...' : 'Execute Complete Workflow'}
          </button>
          
          {workflowResult && (
            <div className="workflow-result">
              <h3>Workflow Results</h3>
              <div className="workflow-step">
                <h4>Step 1: Update Submodule</h4>
                <div className={`status-badge ${workflowResult.workflowResult?.Step1_UpdateSubmodule?.Success ? 'success' : 'warning'}`}>
                  {workflowResult.workflowResult?.Step1_UpdateSubmodule?.Success ? '✓ Success' : '⚠ Warning'}
                </div>
                <p>{workflowResult.workflowResult?.Step1_UpdateSubmodule?.Message}</p>
              </div>
              
              <div className="workflow-step">
                <h4>Step 2: Run Python Script</h4>
                <div className={`status-badge ${workflowResult.workflowResult?.Step2_RunPython?.Success ? 'success' : 'error'}`}>
                  {workflowResult.workflowResult?.Step2_RunPython?.Success ? '✓ Success' : '✗ Failed'}
                </div>
                {workflowResult.workflowResult?.Step2_RunPython?.Output && (
                  <pre className="output-box">{workflowResult.workflowResult.Step2_RunPython.Output}</pre>
                )}
                {workflowResult.workflowResult?.Step2_RunPython?.ErrorOutput && (
                  <pre className="output-box error">{workflowResult.workflowResult.Step2_RunPython.ErrorOutput}</pre>
                )}
                {workflowResult.workflowResult?.Step2_RunPython?.ExecutionTimeMs && (
                  <p className="execution-time">
                    Execution time: {workflowResult.workflowResult.Step2_RunPython.ExecutionTimeMs}ms
                  </p>
                )}
              </div>
              
              <div className="workflow-step">
                <h4>Step 3: Process Excel</h4>
                <div className={`status-badge ${workflowResult.workflowResult?.Step3_ProcessExcel?.Success ? 'success' : 'error'}`}>
                  {workflowResult.workflowResult?.Step3_ProcessExcel?.Success ? '✓ Success' : '✗ Failed'}
                </div>
                {workflowResult.workflowResult?.Step3_ProcessExcel?.RecordId && (
                  <p>Record ID: {workflowResult.workflowResult.Step3_ProcessExcel.RecordId}</p>
                )}
              </div>
            </div>
          )}
        </section>

        <section className="card">
          <h2>Airflow DAGs</h2>
          <button 
            onClick={fetchAirflowDags} 
            className="btn btn-secondary"
          >
            Refresh
          </button>
          
          {airflowDags.length === 0 ? (
            <p className="empty-state">
              No DAGs found. Make sure Airflow is running on port 8080.
            </p>
          ) : (
            <div className="data-table">
              <table>
                <thead>
                  <tr>
                    <th>DAG ID</th>
                    <th>Description</th>
                    <th>Is Paused</th>
                    <th>Tags</th>
                  </tr>
                </thead>
                <tbody>
                  {airflowDags.slice(0, 10).map((dag) => (
                    <tr key={dag.dag_id}>
                      <td>{dag.dag_id}</td>
                      <td>{dag.description || '-'}</td>
                      <td>
                        <span className={`status-badge ${dag.is_paused ? 'error' : 'success'}`}>
                          {dag.is_paused ? 'Paused' : 'Active'}
                        </span>
                      </td>
                      <td>{dag.tags?.map(t => t.name).join(', ') || '-'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        {airflowDagRuns.length > 0 && (
          <section className="card">
            <h2>Recent DAG Runs</h2>
            <div className="data-table">
              <table>
                <thead>
                  <tr>
                    <th>DAG ID</th>
                    <th>Run ID</th>
                    <th>State</th>
                    <th>Start Date</th>
                    <th>End Date</th>
                  </tr>
                </thead>
                <tbody>
                  {airflowDagRuns.map((run) => (
                    <tr key={run.dag_run_id}>
                      <td>{run.dag_id}</td>
                      <td>{run.dag_run_id}</td>
                      <td>
                        <span className={`status-badge ${getStateColor(run.state)}`}>
                          {run.state}
                        </span>
                      </td>
                      <td>{run.start_date ? new Date(run.start_date).toLocaleString() : '-'}</td>
                      <td>{run.end_date ? new Date(run.end_date).toLocaleString() : '-'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )}

        <section className="card">
          <h2>Processed Data Records</h2>
          <button 
            onClick={fetchProcessedData} 
            className="btn btn-secondary"
          >
            Refresh
          </button>
          
          {processedData.length === 0 ? (
            <p className="empty-state">No processed data records found.</p>
          ) : (
            <div className="data-table">
              <table>
                <thead>
                  <tr>
                    <th>ID</th>
                    <th>File Name</th>
                    <th>Status</th>
                    <th>Processed At</th>
                    <th>Rows</th>
                  </tr>
                </thead>
                <tbody>
                  {processedData.map((record) => (
                    <tr key={record.id}>
                      <td>{record.id}</td>
                      <td>{record.excelFileName}</td>
                      <td>
                        <span className={`status-badge ${record.status === 'Success' ? 'success' : 'error'}`}>
                          {record.status}
                        </span>
                      </td>
                      <td>{new Date(record.processedAt).toLocaleString()}</td>
                      <td>{record.dataRowCount}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        {error && (
          <div className="error-message">
            <strong>Error:</strong> {error}
          </div>
        )}
      </main>
    </div>
  )
}

export default App

