# Directory Synchronizer - Veeam Software Task

A console application written in C# that performs one-way synchronization (mirroring) from a source folder to a replica folder. The program ensures that the replica folder is an exact copy of the source folder, periodically updating files based on MD5 checksums.

## Features
- One-way synchronization (Source -> Replica).
- Periodic synchronization based on a user-defined interval.
- **MD5 checksum** verification to detect file changes.
- Operations logging to both console and a log file.
- Handles file creation, deletion, and updates.
- Handles empty directories.
- No third-party synchronization libraries used.

## Usage

Run the application from the command line:

```bash
dotnet run -- --source <path> --replica <path> --logs <path> --interval <seconds>
```

or:

```bash
dotnet build
.\bin\Debug\net10.0\VeeamTask.exe --source <path> --replica <path> --logs <path> --interval <seconds>
```
