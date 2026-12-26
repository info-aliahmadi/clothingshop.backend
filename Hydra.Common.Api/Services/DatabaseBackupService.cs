using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Hangfire;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Hydra.Common.Api.Services
{
    /// <summary>
    /// Manages database backups: creates SQL dumps (via native pg_dump or managed Npgsql fallback),
    /// serves secure downloads, handles deletions, and synchronizes automated recurring schedules.
    /// </summary>
    public class DatabaseBackupService : IDatabaseBackupService
    {
        public const string BackupRecurringJobId = "database-backup-recurring-job";
        private const string SettingKey_Schedule = "DatabaseBackup_Schedule";

        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _hostEnvironment;
        private readonly ILogger<DatabaseBackupService> _logger;
        private readonly ISettingService _settingService;
        private readonly string _backupDirectory;
        private readonly string _metadataFilePath;
        private static readonly SemaphoreSlim _lock = new(1, 1);

        public DatabaseBackupService(
            IConfiguration configuration,
            IHostEnvironment hostEnvironment,
            ILogger<DatabaseBackupService> logger,
            ISettingService settingService)
        {
            _configuration = configuration;
            _hostEnvironment = hostEnvironment;
            _logger = logger;
            _settingService = settingService;

            var basePath = !string.IsNullOrWhiteSpace(_hostEnvironment.ContentRootPath)
                ? _hostEnvironment.ContentRootPath
                : HydraHelper.GetApplicationDirectory();

            _backupDirectory = Path.Combine(basePath, "App_Data", "Backups");
            _metadataFilePath = Path.Combine(_backupDirectory, "backups_metadata.json");

            if (!Directory.Exists(_backupDirectory))
            {
                Directory.CreateDirectory(_backupDirectory);
            }
        }

        public async Task<Result<List<DatabaseBackupModel>>> GetBackupsAsync()
        {
            var result = new Result<List<DatabaseBackupModel>>();

            await _lock.WaitAsync();
            try
            {
                var list = await LoadAndSyncMetadataAsync();
                result.Data = list.OrderByDescending(x => x.CreatedAt).ToList();
                result.Status = ResultStatusEnum.Succeeded;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve database backups list.");
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Failed to retrieve database backups.";
                result.Data = new List<DatabaseBackupModel>();
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<Result<DatabaseBackupModel>> CreateBackupAsync(
            string? creatorName = null,
            CancellationToken cancellationToken = default)
        {
            var result = new Result<DatabaseBackupModel>();
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Default database connection string is not configured.";
                return result;
            }

            NpgsqlConnectionStringBuilder connBuilder;
            try
            {
                connBuilder = new NpgsqlConnectionStringBuilder(connectionString);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Invalid database connection string.");
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Invalid database connection string.";
                return result;
            }

            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var dbName = string.IsNullOrWhiteSpace(connBuilder.Database) ? "database" : connBuilder.Database;
            var fileName = $"backup_{dbName}_{timestamp}.sql";
            var filePath = Path.Combine(_backupDirectory, fileName);

            await _lock.WaitAsync(cancellationToken);
            try
            {
                _logger.LogInformation("Starting database backup for {Database} to {FilePath}...", dbName, filePath);

                var backupSucceeded = false;
                string? failureReason = null;

                // 1. Attempt pg_dump first if available
                var pgDumpPath = FindPgDumpExecutable();
                if (!string.IsNullOrWhiteSpace(pgDumpPath))
                {
                    try
                    {
                        _logger.LogInformation("Found pg_dump at {PgDumpPath}. Executing...", pgDumpPath);
                        backupSucceeded = await RunPgDumpAsync(pgDumpPath, connBuilder, filePath, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "pg_dump execution threw an exception, falling back to C# exporter.");
                        failureReason = ex.Message;
                    }
                }
                else
                {
                    _logger.LogInformation("pg_dump executable not found in PATH or standard paths; using built-in C# exporter.");
                }

                // 2. Fall back to direct Npgsql export if pg_dump was unavailable or failed
                if (!backupSucceeded)
                {
                    try
                    {
                        if (File.Exists(filePath))
                        {
                            File.Delete(filePath);
                        }

                        _logger.LogInformation("Generating database backup via Npgsql direct export...");
                        await CreateBackupViaNpgsqlAsync(connectionString, filePath, cancellationToken);
                        backupSucceeded = File.Exists(filePath) && new FileInfo(filePath).Length > 0;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Npgsql backup generation failed.");
                        failureReason = ex.Message;
                        backupSucceeded = false;
                    }
                }

                if (!backupSucceeded || !File.Exists(filePath))
                {
                    if (File.Exists(filePath))
                    {
                        try { File.Delete(filePath); } catch { /* ignore */ }
                    }

                    result.Status = ResultStatusEnum.Failed;
                    result.Message = $"Database backup failed: {failureReason ?? "Unknown error"}";
                    return result;
                }

                var fileInfo = new FileInfo(filePath);
                var backupId = Guid.NewGuid().ToString("N");
                var model = new DatabaseBackupModel
                {
                    Id = backupId,
                    FileName = fileName,
                    FileSizeBytes = fileInfo.Length,
                    FileSize = FormatBytes(fileInfo.Length),
                    CreatedAt = DateTime.UtcNow,
                    DownloadUrl = $"/Setting/DownloadBackup?id={backupId}",
                    CreatorName = string.IsNullOrWhiteSpace(creatorName) ? "Admin" : creatorName
                };

                var list = await LoadMetadataUnsafeAsync();
                list.Add(model);
                await SaveMetadataUnsafeAsync(list);

                _logger.LogInformation("Database backup {FileName} ({FileSize}) created successfully.", fileName, model.FileSize);

                result.Status = ResultStatusEnum.Succeeded;
                result.Data = model;
                result.Message = "Database backup created successfully.";
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating database backup.");
                result.Status = ResultStatusEnum.Failed;
                result.Message = $"Failed to create database backup: {ex.Message}";
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<Result<bool>> DeleteBackupAsync(string id)
        {
            var result = new Result<bool>();

            if (string.IsNullOrWhiteSpace(id))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Backup id is required.";
                result.Data = false;
                return result;
            }

            await _lock.WaitAsync();
            try
            {
                var list = await LoadAndSyncMetadataAsync();
                var item = list.FirstOrDefault(x =>
                    x.Id.Equals(id, StringComparison.OrdinalIgnoreCase) ||
                    x.FileName.Equals(id, StringComparison.OrdinalIgnoreCase));

                if (item is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = "Backup not found.";
                    result.Data = false;
                    return result;
                }

                var physicalPath = Path.Combine(_backupDirectory, item.FileName);
                if (File.Exists(physicalPath))
                {
                    try
                    {
                        File.Delete(physicalPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not delete physical backup file {FilePath}", physicalPath);
                    }
                }

                list.Remove(item);
                await SaveMetadataUnsafeAsync(list);

                _logger.LogInformation("Database backup {FileName} (id: {Id}) deleted.", item.FileName, item.Id);

                result.Status = ResultStatusEnum.Succeeded;
                result.Data = true;
                result.Message = "Database backup deleted successfully.";
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting database backup {Id}.", id);
                result.Status = ResultStatusEnum.Failed;
                result.Message = $"Failed to delete backup: {ex.Message}";
                result.Data = false;
                return result;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<(bool Succeeded, string? Error, Stream? Stream, string? FileName, string? ContentType)> GetBackupStreamAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return (false, "Backup id is required.", null, null, null);
            }

            await _lock.WaitAsync();
            string? fileName;
            try
            {
                var list = await LoadAndSyncMetadataAsync();
                var item = list.FirstOrDefault(x =>
                    x.Id.Equals(id, StringComparison.OrdinalIgnoreCase) ||
                    x.FileName.Equals(id, StringComparison.OrdinalIgnoreCase));

                if (item is null)
                {
                    return (false, "Backup not found.", null, null, null);
                }

                fileName = item.FileName;
            }
            finally
            {
                _lock.Release();
            }

            var fullBackupDir = Path.GetFullPath(_backupDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var fullFilePath = Path.GetFullPath(Path.Combine(_backupDirectory, fileName));

            var pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (!fullFilePath.StartsWith(fullBackupDir, pathComparison))
            {
                _logger.LogWarning("Potential path traversal attempt detected for backup file: {FileName}", fileName);
                return (false, "Invalid backup file path.", null, null, null);
            }

            if (!File.Exists(fullFilePath))
            {
                return (false, "Backup file not found on disk.", null, null, null);
            }

            try
            {
                var stream = new FileStream(fullFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return (true, null, stream, fileName, "application/octet-stream");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to open stream for backup file {FilePath}", fullFilePath);
                return (false, $"Failed to read backup file: {ex.Message}", null, null, null);
            }
        }

        private async Task<bool> RunPgDumpAsync(
            string pgDumpPath,
            NpgsqlConnectionStringBuilder connBuilder,
            string outputPath,
            CancellationToken cancellationToken)
        {
            var host = string.IsNullOrWhiteSpace(connBuilder.Host) ? "localhost" : connBuilder.Host;
            var port = connBuilder.Port <= 0 ? 5432 : connBuilder.Port;
            var user = string.IsNullOrWhiteSpace(connBuilder.Username) ? "postgres" : connBuilder.Username;
            var db = connBuilder.Database ?? "postgres";

            var startInfo = new ProcessStartInfo
            {
                FileName = pgDumpPath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Use ArgumentList for robust cross-platform argument handling (avoids shell quoting issues on Linux and Windows)
            startInfo.ArgumentList.Add("-h");
            startInfo.ArgumentList.Add(host);
            startInfo.ArgumentList.Add("-p");
            startInfo.ArgumentList.Add(port.ToString());
            startInfo.ArgumentList.Add("-U");
            startInfo.ArgumentList.Add(user);
            startInfo.ArgumentList.Add("-d");
            startInfo.ArgumentList.Add(db);
            startInfo.ArgumentList.Add("-F");
            startInfo.ArgumentList.Add("p");
            startInfo.ArgumentList.Add("-f");
            startInfo.ArgumentList.Add(outputPath);

            if (!string.IsNullOrEmpty(connBuilder.Password))
            {
                startInfo.Environment["PGPASSWORD"] = connBuilder.Password;
            }

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);
            var errorOutput = await errorTask;
            var stdOutput = await outputTask;

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("pg_dump exited with code {ExitCode}. Error: {Error}. Output: {Output}",
                    process.ExitCode, errorOutput, stdOutput);
                return false;
            }

            return File.Exists(outputPath) && new FileInfo(outputPath).Length > 0;
        }

        private async Task CreateBackupViaNpgsqlAsync(
            string connectionString,
            string filePath,
            CancellationToken cancellationToken)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true);
            await using var writer = new StreamWriter(fileStream, new UTF8Encoding(false));

            await writer.WriteLineAsync("-- =============================================================");
            await writer.WriteLineAsync("-- Hydra PostgreSQL Database Backup");
            await writer.WriteLineAsync($"-- Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            await writer.WriteLineAsync("-- =============================================================");
            await writer.WriteLineAsync();
            await writer.WriteLineAsync("SET statement_timeout = 0;");
            await writer.WriteLineAsync("SET lock_timeout = 0;");
            await writer.WriteLineAsync("SET client_encoding = 'UTF8';");
            await writer.WriteLineAsync("SET standard_conforming_strings = on;");
            await writer.WriteLineAsync("SET check_function_bodies = false;");
            await writer.WriteLineAsync("SET client_min_messages = warning;");
            await writer.WriteLineAsync();

            var tables = new List<(string Schema, string Table)>();
            const string tablesSql = @"
                SELECT table_schema, table_name
                FROM information_schema.tables
                WHERE table_type = 'BASE TABLE'
                  AND table_schema NOT IN ('pg_catalog', 'information_schema')
                ORDER BY table_schema, table_name;";

            await using (var cmd = new NpgsqlCommand(tablesSql, connection))
            await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    tables.Add((reader.GetString(0), reader.GetString(1)));
                }
            }

            await writer.WriteLineAsync("SET session_replication_role = 'replica';");
            await writer.WriteLineAsync();

            foreach (var (schema, table) in tables)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await writer.WriteLineAsync("-- -------------------------------------------------------------");
                await writer.WriteLineAsync($"-- Table: \"{schema}\".\"{table}\"");
                await writer.WriteLineAsync("-- -------------------------------------------------------------");

                var columns = new List<(string Name, string DataType, bool IsNullable, string? DefaultValue)>();
                const string columnsSql = @"
                    SELECT column_name, data_type, is_nullable, column_default
                    FROM information_schema.columns
                    WHERE table_schema = @schema AND table_name = @table
                    ORDER BY ordinal_position;";

                await using (var colCmd = new NpgsqlCommand(columnsSql, connection))
                {
                    colCmd.Parameters.AddWithValue("schema", schema);
                    colCmd.Parameters.AddWithValue("table", table);
                    await using var colReader = await colCmd.ExecuteReaderAsync(cancellationToken);
                    while (await colReader.ReadAsync(cancellationToken))
                    {
                        columns.Add((
                            colReader.GetString(0),
                            colReader.GetString(1),
                            string.Equals(colReader.GetString(2), "YES", StringComparison.OrdinalIgnoreCase),
                            colReader.IsDBNull(3) ? null : colReader.GetString(3)
                        ));
                    }
                }

                if (columns.Count == 0) continue;

                var colDefs = columns.Select(c =>
                {
                    var def = $"    \"{c.Name}\" {c.DataType}";
                    if (!c.IsNullable) def += " NOT NULL";
                    if (!string.IsNullOrWhiteSpace(c.DefaultValue)) def += $" DEFAULT {c.DefaultValue}";
                    return def;
                });

                await writer.WriteLineAsync($"CREATE TABLE IF NOT EXISTS \"{schema}\".\"{table}\" (");
                await writer.WriteLineAsync(string.Join(",\n", colDefs));
                await writer.WriteLineAsync(");");
                await writer.WriteLineAsync();

                var quotedColNames = string.Join(", ", columns.Select(c => $"\"{c.Name}\""));
                var selectSql = $"SELECT {quotedColNames} FROM \"{schema}\".\"{table}\"";

                await using (var dataCmd = new NpgsqlCommand(selectSql, connection))
                await using (var dataReader = await dataCmd.ExecuteReaderAsync(cancellationToken))
                {
                    var batch = new List<string>(100);
                    while (await dataReader.ReadAsync(cancellationToken))
                    {
                        var values = new string[columns.Count];
                        for (int i = 0; i < columns.Count; i++)
                        {
                            if (await dataReader.IsDBNullAsync(i, cancellationToken))
                            {
                                values[i] = "NULL";
                            }
                            else
                            {
                                var val = dataReader.GetValue(i);
                                values[i] = FormatSqlLiteral(val);
                            }
                        }
                        batch.Add($"({string.Join(", ", values)})");

                        if (batch.Count >= 100)
                        {
                            await writer.WriteLineAsync($"INSERT INTO \"{schema}\".\"{table}\" ({quotedColNames}) VALUES");
                            await writer.WriteLineAsync(string.Join(",\n", batch) + ";");
                            batch.Clear();
                        }
                    }

                    if (batch.Count > 0)
                    {
                        await writer.WriteLineAsync($"INSERT INTO \"{schema}\".\"{table}\" ({quotedColNames}) VALUES");
                        await writer.WriteLineAsync(string.Join(",\n", batch) + ";");
                    }
                }

                await writer.WriteLineAsync();
            }

            await writer.WriteLineAsync("SET session_replication_role = 'origin';");
            await writer.WriteLineAsync();
            await writer.FlushAsync(cancellationToken);
        }

        private static string FormatSqlLiteral(object value)
        {
            if (value is null || value is DBNull) return "NULL";

            return value switch
            {
                bool b => b ? "TRUE" : "FALSE",
                sbyte or byte or short or ushort or int or uint or long or ulong => Convert.ToString(value, CultureInfo.InvariantCulture)!,
                float f => f.ToString("G9", CultureInfo.InvariantCulture),
                double d => d.ToString("G17", CultureInfo.InvariantCulture),
                decimal m => m.ToString(CultureInfo.InvariantCulture),
                DateTime dt => $"'{dt:yyyy-MM-dd HH:mm:ss.ffffff+00}'",
                DateTimeOffset dto => $"'{dto:yyyy-MM-dd HH:mm:ss.ffffffzzz}'",
                Guid g => $"'{g}'",
                byte[] bytes => $"'\\x{Convert.ToHexString(bytes)}'",
                string s => $"'{s.Replace("'", "''")}'",
                _ => $"'{value.ToString()?.Replace("'", "''")}'"
            };
        }

        private string? FindPgDumpExecutable()
        {
            var customPath = _configuration["DatabaseBackup:PgDumpPath"]
                ?? Environment.GetEnvironmentVariable("PG_DUMP_PATH");
            if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
                return customPath;

            if (OperatingSystem.IsWindows())
            {
                var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                var pgDir = Path.Combine(programFiles, "PostgreSQL");
                if (Directory.Exists(pgDir))
                {
                    try
                    {
                        var match = Directory.GetFiles(pgDir, "pg_dump.exe", SearchOption.AllDirectories)
                            .OrderByDescending(f => f)
                            .FirstOrDefault();
                        if (match != null) return match;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Error searching Program Files for pg_dump.exe");
                    }
                }

                var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                if (!string.IsNullOrEmpty(programFilesX86))
                {
                    var pgDirX86 = Path.Combine(programFilesX86, "PostgreSQL");
                    if (Directory.Exists(pgDirX86))
                    {
                        try
                        {
                            var match = Directory.GetFiles(pgDirX86, "pg_dump.exe", SearchOption.AllDirectories)
                                .OrderByDescending(f => f)
                                .FirstOrDefault();
                            if (match != null) return match;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogDebug(ex, "Error searching Program Files (x86) for pg_dump.exe");
                        }
                    }
                }
            }
            else
            {
                // Linux / macOS standard binary paths
                string[] standardUnixPaths =
                {
                    "/usr/bin/pg_dump",
                    "/usr/local/bin/pg_dump",
                    "/bin/pg_dump",
                    "/opt/homebrew/bin/pg_dump"
                };

                foreach (var path in standardUnixPaths)
                {
                    if (File.Exists(path))
                        return path;
                }

                // Linux Debian/Ubuntu PostgreSQL packages install into /usr/lib/postgresql/<version>/bin/pg_dump
                const string linuxPgLibDir = "/usr/lib/postgresql";
                if (Directory.Exists(linuxPgLibDir))
                {
                    try
                    {
                        var match = Directory.GetFiles(linuxPgLibDir, "pg_dump", SearchOption.AllDirectories)
                            .OrderByDescending(f => f)
                            .FirstOrDefault();
                        if (match != null) return match;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Error searching /usr/lib/postgresql for pg_dump");
                    }
                }
            }

            var testName = OperatingSystem.IsWindows() ? "pg_dump.exe" : "pg_dump";
            var pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                {
                    try
                    {
                        var candidate = Path.Combine(dir.Trim(), testName);
                        if (File.Exists(candidate))
                            return candidate;
                    }
                    catch
                    {
                        // Ignore invalid PATH entries
                    }
                }
            }

            return null;
        }

        private async Task<List<DatabaseBackupModel>> LoadAndSyncMetadataAsync()
        {
            var list = await LoadMetadataUnsafeAsync();

            var physicalFiles = Directory.Exists(_backupDirectory)
                ? Directory.GetFiles(_backupDirectory, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => f.EndsWith(".sql", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".dump", StringComparison.OrdinalIgnoreCase))
                    .Select(Path.GetFileName)
                    .Where(f => !string.IsNullOrEmpty(f))
                    .Select(f => f!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var changed = false;

            // Remove metadata entries whose files were deleted externally
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!physicalFiles.Contains(list[i].FileName))
                {
                    list.RemoveAt(i);
                    changed = true;
                }
            }

            // Add any physical files that are missing from metadata
            foreach (var fileName in physicalFiles)
            {
                if (!list.Any(x => x.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)))
                {
                    var fullPath = Path.Combine(_backupDirectory, fileName);
                    var fi = new FileInfo(fullPath);
                    var newId = Guid.NewGuid().ToString("N");
                    list.Add(new DatabaseBackupModel
                    {
                        Id = newId,
                        FileName = fileName,
                        FileSizeBytes = fi.Length,
                        FileSize = FormatBytes(fi.Length),
                        CreatedAt = fi.CreationTimeUtc,
                        DownloadUrl = $"/Setting/DownloadBackup?id={newId}",
                        CreatorName = "System"
                    });
                    changed = true;
                }
            }

            if (changed)
            {
                await SaveMetadataUnsafeAsync(list);
            }

            return list;
        }

        private async Task<List<DatabaseBackupModel>> LoadMetadataUnsafeAsync()
        {
            if (!File.Exists(_metadataFilePath))
            {
                return new List<DatabaseBackupModel>();
            }

            try
            {
                await using var stream = File.OpenRead(_metadataFilePath);
                var items = await JsonSerializer.DeserializeAsync<List<DatabaseBackupModel>>(stream);
                return items ?? new List<DatabaseBackupModel>();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not deserialize backup metadata file. Recreating fresh list.");
                return new List<DatabaseBackupModel>();
            }
        }

        private async Task SaveMetadataUnsafeAsync(List<DatabaseBackupModel> list)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                await using var stream = File.Create(_metadataFilePath);
                await JsonSerializer.SerializeAsync(stream, list, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save backup metadata file.");
            }
        }

        public Task<Result<DatabaseBackupScheduleModel>> GetScheduleAsync()
        {
            var result = new Result<DatabaseBackupScheduleModel>();
            try
            {
                var setting = _settingService.GetByKey(SettingKey_Schedule);
                if (setting != null && !string.IsNullOrWhiteSpace(setting.Value))
                {
                    var model = JsonSerializer.Deserialize<DatabaseBackupScheduleModel>(setting.Value);
                    if (model != null)
                    {
                        ComputeNextRun(model);
                        result.Data = model;
                        result.Status = ResultStatusEnum.Succeeded;
                        return Task.FromResult(result);
                    }
                }

                var defaultModel = new DatabaseBackupScheduleModel
                {
                    IsEnabled = false,
                    Interval = BackupScheduleInterval.Daily
                };
                result.Data = defaultModel;
                result.Status = ResultStatusEnum.Succeeded;
                return Task.FromResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load database backup schedule setting.");
                result.Status = ResultStatusEnum.Failed;
                result.Message = "Failed to load backup schedule.";
                result.Data = new DatabaseBackupScheduleModel();
                return Task.FromResult(result);
            }
        }

        public async Task<Result<DatabaseBackupScheduleModel>> UpdateScheduleAsync(DatabaseBackupScheduleModel model)
        {
            var result = new Result<DatabaseBackupScheduleModel>();
            try
            {
                var existing = (await GetScheduleAsync()).Data ?? new DatabaseBackupScheduleModel();
                existing.IsEnabled = model.IsEnabled;
                existing.Interval = model.Interval;

                ComputeNextRun(existing);

                var json = JsonSerializer.Serialize(existing);
                _settingService.AddOrUpdate(new SiteSetting
                {
                    Key = SettingKey_Schedule,
                    Value = json,
                    ValueType = SettingValueTypeEnum.Json
                });

                SyncHangfireJob(existing);

                result.Data = existing;
                result.Status = ResultStatusEnum.Succeeded;
                result.Message = "Backup schedule updated successfully.";
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update database backup schedule.");
                result.Status = ResultStatusEnum.Failed;
                result.Message = $"Failed to update backup schedule: {ex.Message}";
                return result;
            }
        }

        public async Task ExecuteScheduledBackupAsync(CancellationToken cancellationToken = default)
        {
            var schedule = (await GetScheduleAsync()).Data;
            if (schedule == null || !schedule.IsEnabled)
            {
                _logger.LogInformation("Database backup scheduled job triggered, but schedule is disabled. Skipping.");
                return;
            }

            // Check if it's due according to the interval
            if (schedule.LastRunUtc.HasValue)
            {
                var daysSinceLast = (DateTime.UtcNow - schedule.LastRunUtc.Value).TotalDays;
                var requiredDays = (int)schedule.Interval;
                if (daysSinceLast < (requiredDays - 0.1))
                {
                    _logger.LogInformation("Scheduled backup skipped (ran {Days:F1} days ago, interval is {Required} days).",
                        daysSinceLast, requiredDays);
                    return;
                }
            }

            _logger.LogInformation("Executing automated recurring database backup (Interval: {Interval})...", schedule.Interval);
            var backupResult = await CreateBackupAsync("Scheduled Job", cancellationToken);

            if (backupResult.Succeeded)
            {
                schedule.LastRunUtc = DateTime.UtcNow;
                ComputeNextRun(schedule);

                try
                {
                    _settingService.AddOrUpdate(new SiteSetting
                    {
                        Key = SettingKey_Schedule,
                        Value = JsonSerializer.Serialize(schedule),
                        ValueType = SettingValueTypeEnum.Json
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to persist LastRunUtc for database backup schedule.");
                }
            }
            else
            {
                _logger.LogError("Scheduled database backup failed: {Message}", backupResult.Message);
            }
        }

        private static void ComputeNextRun(DatabaseBackupScheduleModel model)
        {
            if (!model.IsEnabled)
            {
                model.NextRunUtc = null;
                return;
            }

            var baseTime = model.LastRunUtc ?? DateTime.UtcNow;
            model.NextRunUtc = model.Interval switch
            {
                BackupScheduleInterval.Daily => baseTime.AddDays(1),
                BackupScheduleInterval.Every3Days => baseTime.AddDays(3),
                BackupScheduleInterval.Weekly => baseTime.AddDays(7),
                BackupScheduleInterval.Monthly => baseTime.AddDays(30),
                _ => baseTime.AddDays(1)
            };
        }

        private void SyncHangfireJob(DatabaseBackupScheduleModel model)
        {
            try
            {
                if (model.IsEnabled)
                {
                    // "0 3 * * *" cron: Fires daily at 03:00 UTC during off-peak hours.
                    // Instead of scheduling separate crons for 1, 3, 7, and 30 days, Hangfire evaluates daily
                    // and ExecuteScheduledBackupAsync checks if the selected interval has elapsed since LastRunUtc.
                    RecurringJob.AddOrUpdate<IDatabaseBackupService>(
                        BackupRecurringJobId,
                        service => service.ExecuteScheduledBackupAsync(CancellationToken.None),
                        "0 3 * * *");

                    _logger.LogInformation("Registered recurring Hangfire job {JobId} (0 3 * * * UTC).", BackupRecurringJobId);
                }
                else
                {
                    RecurringJob.RemoveIfExists(BackupRecurringJobId);
                    _logger.LogInformation("Removed recurring Hangfire job {JobId}.", BackupRecurringJobId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not synchronize Hangfire recurring job for database backup.");
            }
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes <= 0) return "0 B";
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            int i = (int)Math.Floor(Math.Log(bytes) / Math.Log(1024));
            if (i >= units.Length) i = units.Length - 1;
            double num = bytes / Math.Pow(1024, i);
            return $"{num:F2} {units[i]}";
        }
    }
}
