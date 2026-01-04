using System.Data.SQLite;
using System.IO;

namespace WindowsOptimizerWPF.Services;

public class LocalDataService
{
    private static readonly Lazy<LocalDataService> _instance = new(() => new LocalDataService());
    public static LocalDataService Instance => _instance.Value;

    private readonly string _connectionString;
    private readonly string _dbPath;

    private LocalDataService()
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WindowsOptimizer");
        Directory.CreateDirectory(appDataPath);
        _dbPath = Path.Combine(appDataPath, "optimizer.db");
        _connectionString = $"Data Source={_dbPath};Version=3;";
    }

    public void InitializeDatabase()
    {
        if (!File.Exists(_dbPath))
        {
            SQLiteConnection.CreateFile(_dbPath);
        }

        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();

        var createTablesSql = @"
            CREATE TABLE IF NOT EXISTS UserConfig (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Key TEXT UNIQUE NOT NULL,
                Value TEXT,
                DataType INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS OptimizationProfile (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT,
                IsSystemDefault BOOLEAN DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS OptimizationAction (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfileId INTEGER NOT NULL,
                Module TEXT NOT NULL,
                Action TEXT NOT NULL,
                Parameters TEXT,
                [Order] INTEGER DEFAULT 0,
                FOREIGN KEY (ProfileId) REFERENCES OptimizationProfile(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ScanHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP,
                Module TEXT NOT NULL,
                ItemsFound INTEGER DEFAULT 0,
                Details TEXT
            );

            CREATE TABLE IF NOT EXISTS PerformanceSnapshot (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP,
                CpuUsage REAL,
                MemoryUsage REAL,
                GpuUsage REAL,
                AvailableMemoryMB INTEGER,
                Notes TEXT
            );
        ";

        using var command = new SQLiteCommand(createTablesSql, connection);
        command.ExecuteNonQuery();
    }

    public string? GetConfig(string key)
    {
        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();
        using var command = new SQLiteCommand("SELECT Value FROM UserConfig WHERE Key = @key", connection);
        command.Parameters.AddWithValue("@key", key);
        return command.ExecuteScalar()?.ToString();
    }

    public void SetConfig(string key, string value, int dataType = 0)
    {
        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();
        using var command = new SQLiteCommand(@"
            INSERT OR REPLACE INTO UserConfig (Key, Value, DataType) 
            VALUES (@key, @value, @dataType)", connection);
        command.Parameters.AddWithValue("@key", key);
        command.Parameters.AddWithValue("@value", value);
        command.Parameters.AddWithValue("@dataType", dataType);
        command.ExecuteNonQuery();
    }

    public void AddScanHistory(string module, int itemsFound, string? details = null)
    {
        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();
        using var command = new SQLiteCommand(@"
            INSERT INTO ScanHistory (Module, ItemsFound, Details) 
            VALUES (@module, @itemsFound, @details)", connection);
        command.Parameters.AddWithValue("@module", module);
        command.Parameters.AddWithValue("@itemsFound", itemsFound);
        command.Parameters.AddWithValue("@details", details ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }

    public void AddPerformanceSnapshot(float cpuUsage, float memoryUsage, float gpuUsage, int availableMemoryMB, string? notes = null)
    {
        using var connection = new SQLiteConnection(_connectionString);
        connection.Open();
        using var command = new SQLiteCommand(@"
            INSERT INTO PerformanceSnapshot (CpuUsage, MemoryUsage, GpuUsage, AvailableMemoryMB, Notes) 
            VALUES (@cpu, @memory, @gpu, @availMem, @notes)", connection);
        command.Parameters.AddWithValue("@cpu", cpuUsage);
        command.Parameters.AddWithValue("@memory", memoryUsage);
        command.Parameters.AddWithValue("@gpu", gpuUsage);
        command.Parameters.AddWithValue("@availMem", availableMemoryMB);
        command.Parameters.AddWithValue("@notes", notes ?? (object)DBNull.Value);
        command.ExecuteNonQuery();
    }
}
