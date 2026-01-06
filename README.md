# Airflow Dashboard - Python Model Integration

A demo system that integrates a Python submodule into a .NET Core project with a React frontend.

## Project Structure

```
git-submodule/
├── src/
│   └── AirflowDashboard.Api/          # .NET Core Web API
│       ├── Controllers/               # API Controllers
│       ├── Services/                  # Business Logic Services
│       ├── Data/                      # Database Context & Models
│       └── Program.cs
├── frontend/                          # React Frontend (Vite)
│   └── src/
│       ├── App.jsx
│       └── main.jsx
└── ExternalModels/
    └── PythonModel/                   # Git Submodule (after adding)
```

## System Requirements

- .NET 8.0 SDK
- Node.js 18+ (for React)
- Python 3.x (for running scripts)
- Git
- SQL Server LocalDB (or SQL Server)

## Installation and Setup

### 1. Adding Git Submodule

```bash
git submodule add git@github.com:yosshor/airflow-dashboard.git ExternalModels/PythonModel
```

Or if the repository is public:

```bash
git submodule add https://github.com/yosshor/airflow-dashboard.git ExternalModels/PythonModel
```

### 2. Installing Backend (.NET)

```bash
cd src/AirflowDashboard.Api
dotnet restore
dotnet build
```

### 3. Installing Frontend (React)

```bash
cd frontend
npm install
```

### 4. Database Configuration

Update `appsettings.json` with your SQL Server connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AirflowDashboard;Trusted_Connection=True;"
  }
}
```

### 5. Python Configuration

If Python is not in your PATH, update `appsettings.json`:

```json
{
  "Python": {
    "ExecutablePath": "C:\\Python39\\python.exe"
  }
}
```

## Running the Application

### Backend

```bash
cd src/AirflowDashboard.Api
dotnet run
```

The server will run on `http://localhost:5000`

### Frontend

```bash
cd frontend
npm run dev
```

The application will run on `http://localhost:3000`

## API Endpoints

### Submodule Management

- `POST /api/submodule/update` - Updates the submodule to the latest commit
- `GET /api/submodule/commit-hash` - Returns the current commit hash

### Python Execution

- `POST /api/python/execute?scriptName=main.py&arguments=...` - Executes a Python script

### Data Processing

- `POST /api/data/process-excel?fileName=output.xlsx` - Processes an Excel file and stores it in the database
- `GET /api/data` - Returns all processed records
- `GET /api/data/{id}` - Returns a specific record

### Workflow

- `POST /api/workflow/execute?scriptName=main.py&excelFileName=output.xlsx` - Executes the complete workflow

## Workflow Flow

1. **Update Submodule** - Pulls the latest changes from the Git repository
2. **Run Python Script** - Executes the Python script (should create `output.xlsx`)
3. **Process Excel** - Reads the Excel file, converts to JSON, and stores in SQL Server

## Python Model Structure

The submodule should contain:

- `main.py` - The main script
- Any additional files required by the model

The script should save the output to `output.xlsx` (or another configured name).

## Example Python Script

```python
import pandas as pd

# Generate sample data
data = {
    'Name': ['Alice', 'Bob', 'Charlie'],
    'Value': [100, 200, 150]
}

df = pd.DataFrame(data)
df.to_excel('output.xlsx', index=False)
print("Excel file generated successfully!")
```

## Notes

- The submodule must be initialized before use
- Ensure Python is installed and available in PATH
- Ensure write permissions to the submodule directory
- The Excel file should use the same name each time (or pass the name via query parameter)

## Future Development

- Add authentication/authorization
- Add scheduled jobs (Hangfire/Quartz) for automatic updates
- Add advanced error handling
- Add more detailed logging
- Add unit tests
