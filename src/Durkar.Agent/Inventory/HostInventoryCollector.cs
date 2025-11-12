using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
#pragma warning disable CA1416

namespace Durkar.Agent.Inventory;

public class HostInventoryCollector
{
    public HostInventorySnapshot Collect()
    {
        var snapshot = new HostInventorySnapshot
        {
            CapturedUtc = DateTime.UtcNow
        };

        if (!OperatingSystem.IsWindows())
        {
            return snapshot;
        }

        try
        {
            snapshot.OperatingSystem = QueryOperatingSystem();
        }
        catch
        {
            // ignore OS collection failures
        }

        try
        {
            foreach (var cpu in QueryProcessors())
            {
                snapshot.Processors.Add(cpu);
            }
        }
        catch
        {
            // ignore CPU collection failures
        }

        try
        {
            foreach (var module in QueryMemoryModules())
            {
                snapshot.MemoryModules.Add(module);
            }
        }
        catch
        {
            // ignore memory collection failures
        }

        try
        {
            foreach (var disk in QueryDisks())
            {
                snapshot.Disks.Add(disk);
            }
        }
        catch
        {
            // ignore disk collection failures
        }

        return snapshot;
    }

    private static OperatingSystemInfo? QueryOperatingSystem()
    {
        using var searcher = new ManagementObjectSearcher("SELECT Caption, Version, OSArchitecture, BuildNumber FROM Win32_OperatingSystem");
        using var collection = searcher.Get();
        var obj = collection.Cast<ManagementBaseObject>().FirstOrDefault();
        if (obj is null)
        {
            return null;
        }

        return new OperatingSystemInfo(
            obj["Caption"]?.ToString(),
            obj["Version"]?.ToString(),
            obj["OSArchitecture"]?.ToString(),
            obj["BuildNumber"]?.ToString());
    }

    private static IEnumerable<ProcessorInfo> QueryProcessors()
    {
        using var searcher = new ManagementObjectSearcher("SELECT Name, Manufacturer, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed FROM Win32_Processor");
        using var collection = searcher.Get();
        foreach (var obj in collection.Cast<ManagementBaseObject>())
        {
            yield return new ProcessorInfo(
                obj["Name"]?.ToString(),
                obj["Manufacturer"]?.ToString(),
                TryConvert<int>(obj["NumberOfCores"]),
                TryConvert<int>(obj["NumberOfLogicalProcessors"]),
                TryConvert<int>(obj["MaxClockSpeed"]));
        }
    }

    private static IEnumerable<MemoryModuleInfo> QueryMemoryModules()
    {
        using var searcher = new ManagementObjectSearcher("SELECT BankLabel, Capacity, Speed, Manufacturer, SerialNumber FROM Win32_PhysicalMemory");
        using var collection = searcher.Get();
        foreach (var obj in collection.Cast<ManagementBaseObject>())
        {
            yield return new MemoryModuleInfo(
                obj["BankLabel"]?.ToString(),
                obj["Manufacturer"]?.ToString(),
                obj["SerialNumber"]?.ToString(),
                TryConvert<long>(obj["Capacity"]),
                TryConvert<int>(obj["Speed"]));
        }
    }

    private static IEnumerable<DiskInfo> QueryDisks()
    {
        using var searcher = new ManagementObjectSearcher("SELECT DeviceID, Size, FreeSpace, VolumeName FROM Win32_LogicalDisk WHERE DriveType = 3");
        using var collection = searcher.Get();
        foreach (var obj in collection.Cast<ManagementBaseObject>())
        {
            yield return new DiskInfo(
                obj["DeviceID"]?.ToString(),
                obj["VolumeName"]?.ToString(),
                TryConvert<long>(obj["Size"]),
                TryConvert<long>(obj["FreeSpace"]));
        }
    }

    private static T? TryConvert<T>(object? value) where T : struct
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            return (T)Convert.ChangeType(value, typeof(T));
        }
        catch
        {
            return null;
        }
    }
}

public sealed class HostInventorySnapshot
{
    public DateTime CapturedUtc { get; set; }
    public OperatingSystemInfo? OperatingSystem { get; set; }
    public IList<ProcessorInfo> Processors { get; } = new List<ProcessorInfo>();
    public IList<MemoryModuleInfo> MemoryModules { get; } = new List<MemoryModuleInfo>();
    public IList<DiskInfo> Disks { get; } = new List<DiskInfo>();
}

public sealed record OperatingSystemInfo(string? Name, string? Version, string? Architecture, string? Build);

public sealed record ProcessorInfo(string? Name, string? Manufacturer, int? Cores, int? LogicalProcessors, int? MaxClockMHz);

public sealed record MemoryModuleInfo(string? Slot, string? Manufacturer, string? SerialNumber, long? CapacityBytes, int? SpeedMHz);

public sealed record DiskInfo(string? DeviceId, string? VolumeName, long? SizeBytes, long? FreeBytes);

#pragma warning restore CA1416

