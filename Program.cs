using System.Security.Cryptography;

// --- ARGUMENT PARSING ---

string? sourcePath = null;
string? replicaPath = null;
string? logsPath = null;
var interval = 0;

// Get and parse arguments
for (var i = 0; i < args.Length; i += 2)
{
    var arg = args[i];
    var value = i + 1 < args.Length ? args[i + 1] : null;

    switch (arg)
    {
        case "--source":
        case "-s":
            sourcePath = value;
            break;

        case "--replica":
        case "-r":
            replicaPath = value;
            break;

        case "--logs":
        case "-l":
            logsPath = value;
            break;

        case "--interval":
        case "-i":
            if (int.TryParse(value, out var parsedInterval)) interval = parsedInterval;
            break;

        case "--help":
        case "-h":
            Console.WriteLine(
                "--source / -s : Source directory path.\n--replica / -r : Replica directory path.\n--logs / -l : Logs file directory path.\n--interval / -i : Interval in seconds.");
            return;
    }
}

// --- VALIDATION ---

if (string.IsNullOrEmpty(sourcePath) ||
    string.IsNullOrEmpty(replicaPath) ||
    string.IsNullOrEmpty(logsPath) ||
    interval <= 0)
{
    Console.WriteLine(
        "Invalid arguments\n--source / -s : Source directory path\n--replica / -r : Replica directory path\n--logs / -l : Logs file directory path\n--interval / -i : Interval in seconds");
    return;
}

if (!Directory.Exists(sourcePath))
{
    Console.WriteLine("Source directory does not exist.");
    return;
}

if (!Directory.Exists(replicaPath)) Directory.CreateDirectory(replicaPath);

var logDirectory = Path.GetDirectoryName(logsPath);
if (!string.IsNullOrEmpty(logDirectory) && !Directory.Exists(logDirectory)) Directory.CreateDirectory(logDirectory);

var logger = new Logger(logsPath);
logger.Log("Task started");

// --- MAIN LOOP ---

while (true)
{
    try
    {
        logger.Log("[START]            Synchronization started");

        // Remove files from replica that doesn't exist in source
        var replicaFiles = Directory.GetFiles(replicaPath, "*", SearchOption.AllDirectories);
        foreach (var replicaFile in replicaFiles)
        {
            var relativePath = Path.GetRelativePath(replicaPath, replicaFile);
            var sourceFileToCheck = Path.Combine(sourcePath, relativePath);

            if (!File.Exists(sourceFileToCheck))
            {
                logger.Log($"[DELETE FILE]      {relativePath}");

                if (File.Exists(replicaFile)) File.Delete(replicaFile);
            }
        }

        // Remove directories from replica that doesn't exist in source
        var replicaDirectories = Directory.GetDirectories(replicaPath, "*", SearchOption.AllDirectories);
        foreach (var replicaDirectory in replicaDirectories)
        {
            var relativePath = Path.GetRelativePath(replicaPath, replicaDirectory);
            var sourceDirectoryToCheck = Path.Combine(sourcePath, relativePath);

            if (!Directory.Exists(sourceDirectoryToCheck))
            {
                logger.Log($"[DELETE DIRECTORY] {relativePath}");

                if (Directory.Exists(replicaDirectory)) Directory.Delete(replicaDirectory, true);
            }
        }

        // Create directories in replica that exists in source
        var sourceDirectories = Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories);
        foreach (var sourceDirectory in sourceDirectories)
        {
            var relativePath = Path.GetRelativePath(sourcePath, sourceDirectory);
            var destinationDirectory = Path.Combine(replicaPath, relativePath);

            if (!Directory.Exists(destinationDirectory))
            {
                logger.Log($"[CREATE DIRECTORY] {relativePath}");
                Directory.CreateDirectory(destinationDirectory);
            }
        }

        // Create files in replica that exists in source
        var sourceFiles = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);
        foreach (var sourceFile in sourceFiles)
        {
            var relativePath = Path.GetRelativePath(sourcePath, sourceFile);
            var destinationPath = Path.Combine(replicaPath, relativePath);

            var needToSynchronize = false;

            // Check if replica file exists in replica directory
            if (File.Exists(destinationPath))
            {
                // Check if files are equal
                var sourceChecksum = CalculateMd5(sourceFile);
                var destinationChecksum = CalculateMd5(destinationPath);

                if (sourceChecksum != destinationChecksum)
                {
                    logger.Log($"[UPDATE FILE]      {relativePath}");
                    needToSynchronize = true;
                }
            }
            else
            {
                logger.Log($"[CREATE FILE]      {relativePath}");
                needToSynchronize = true;
            }

            // Synchronize replica with source
            if (needToSynchronize) File.Copy(sourceFile, destinationPath, true);
        }

        logger.Log("[SUCCESS]          Synchronization finished");
    }
    catch (Exception ex)
    {
        logger.Log($"[ERROR]            Synchronization failed: {ex.Message}");
    }

    Thread.Sleep(interval * 1000);
}

// --- HELPER METHODS & CLASSES ---

static string CalculateMd5(string filePath)
{
    using var md5 = MD5.Create();
    using var stream = File.OpenRead(filePath);
    var hash = md5.ComputeHash(stream);
    return Convert.ToHexStringLower(hash);
}

internal class Logger(string logsPath)
{
    public void Log(string text)
    {
        var message = $"[{DateTime.Now}] {text}";
        Console.WriteLine(message);
        File.AppendAllText(logsPath, message + Environment.NewLine);
    }
}