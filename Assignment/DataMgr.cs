namespace MUDBLAZORSPRINT2.Assignment;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Hosting;

public struct ColumnData
{
    public string DisplayName;
    public string FirstName;
    public string LastName;
    public string WorkEmail;
    public string cloudLifecycleState;
    public string IdentityId;
    public string IsManager;
    public string Department;
    public string JobTitle;
    public bool IsManuallyFlagged;  // user-toggled flag
    public string Uid;
    public string AccessType;
    public string AccessSourceName;
    public string AccessDisplayName;
    public string AccessDescription;
    public bool IsElevatedAccess;     // flagged if any access contains admin/superuser/manager
    public bool IsDangerousInactive;  // dark red: inactive + admin/super/manager access

    public ColumnData(
        string displayName, string firstName, string lastName, string workEmail,
        string cloudLifecycleState, string identityId, string isManager,
        string department, string jobTitle, string uid, string accessType,
        string accessSourceName)
    {
        DisplayName = displayName;
        FirstName = firstName;
        LastName = lastName;
        WorkEmail = workEmail;
        this.cloudLifecycleState = cloudLifecycleState;
        IdentityId = identityId;
        IsManager = isManager;
        Department = department;
        JobTitle = jobTitle;
        Uid = uid;
        AccessType = accessType;
        AccessSourceName = accessSourceName;
    }
}

public class DeptAccessDebug
{
    public string Department { get; set; }
    public double AverageAccessCount { get; set; }
    public List<UserAccessDebug> Users { get; set; } = new();
}

public class UserAccessDebug
{
    public string Uid { get; set; }
    public string Name { get; set; }
    public int AccessCount { get; set; }
    public List<string> Accesses { get; set; } = new();
    public bool IsElevatedAccess { get; set; }
}

public class SystemDetail
{
    public string SourceSystem { get; set; } = string.Empty;
    public string Access { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Flagged { get; set; } = string.Empty;
    public string FlagReason { get; set; } = string.Empty;
}


public class DataMgr
{
    public List<ColumnData> EmployeeList
{
    get
    {
        load();

        // Return a safe copy
        return oge_data.ToList();
    }
}
public event Action? OnDataChanged;

private void NotifyChange()
{
    OnDataChanged?.Invoke();
}
    public List<ColumnData> oge_data = new List<ColumnData>();
    private readonly IWebHostEnvironment _webHostEnvironment;
    private string _csvFilePath = string.Empty;
    private HashSet<string> _manualFlags = new();

public void SetManualFlag(string uid, bool flagged)
{
    if (string.IsNullOrWhiteSpace(uid)) return;

    if (flagged)
        _manualFlags.Add(uid);
    else
        _manualFlags.Remove(uid);

    NotifyChange(); // 🔥 triggers UI updates everywhere
}

public bool IsManuallyFlagged(string uid)
{
    return _manualFlags.Contains(uid);
}

public IEnumerable<string> GetManualFlags()
{
    return _manualFlags;
}
// Add this second constructor to DataMgr
public DataMgr()
{
    // Walk up from the assembly location to find the content root
    var baseDir = AppContext.BaseDirectory;
    _csvFilePath = Path.Combine(baseDir, "Francis Tuttle Identities_Basic.csv");
    
    // Fallback: try a few common locations
    if (!File.Exists(_csvFilePath))
    {
        var projectDir = Directory.GetCurrentDirectory();
        _csvFilePath = Path.Combine(projectDir, "Francis Tuttle Identities_Basic.csv");
    }
}

    private static bool IsEmployeeBaseAccess(string? accessName)
    {
        if (string.IsNullOrWhiteSpace(accessName)) return true;
        return accessName.Contains("Employee", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("Base Account", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsElevatedAccessName(string? accessName)
    {
        if (string.IsNullOrWhiteSpace(accessName)) return false;
        return accessName.Contains("admin", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("superuser", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("manager", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("managerial", StringComparison.OrdinalIgnoreCase);
    }

    private readonly object _lock = new();

void load()
{
    lock (_lock)
    {
        if (oge_data.Count == 0)
        {
            if (!File.Exists(_csvFilePath))
            {
                Console.WriteLine($"CSV file not found at: {_csvFilePath}");
                return;
            }

            using (StreamReader reader = new StreamReader(_csvFilePath))
            {
                string? header = reader.ReadLine();

                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] parts = SplitCsvLine(line);

                    if (parts.Length < 13)
                    {
                        Console.WriteLine("Skipping invalid line: " + line);
                        continue;
                    }

                    ColumnData data_line = new ColumnData(
                        displayName: parts[0],
                        firstName: parts[1],
                        lastName: parts[2],
                        workEmail: parts[3],
                        cloudLifecycleState: parts[4],
                        identityId: parts[5],
                        isManager: parts[6],
                        department: parts[7],
                        jobTitle: parts[8],
                        uid: parts[9],
                        accessType: parts[10],
                        accessSourceName: parts[10]
                    );

                    data_line.AccessDisplayName = parts[11];

                    oge_data.Add(data_line);
                }
            }
        }
    }
}

    private static string[] SplitCsvLine(string line)
    {
        var fields = new List<string>();
        bool inQuotes = false;
        var current = new System.Text.StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
                inQuotes = !inQuotes;
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else
                current.Append(c);
        }

        fields.Add(current.ToString().Trim());
        return fields.ToArray();
    }

    private static bool IsDangerousAccess(string? accessName)
    {
        if (string.IsNullOrWhiteSpace(accessName)) return false;
        return accessName.Contains("admin", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("superuser", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("manager", StringComparison.OrdinalIgnoreCase)
            || accessName.Contains("managerial", StringComparison.OrdinalIgnoreCase);
    }

    public void PrintAllInactiveInfo()
    {
        load();
        Console.WriteLine("Inactive Users and Their Systems:");
        foreach (var user in GetInactiveUsersAndSystems())
            Console.WriteLine($"- {user.Name}: {string.Join(", ", user.Systems)}");

        Console.WriteLine($"\nTotal Inactive Users: {GetInactiveUsersCount()}\n");

        Console.WriteLine("Inactive Users Per Department:");
        foreach (var kvp in GetInactiveUsersPerDepartment())
            Console.WriteLine($"- {kvp.Key}: {kvp.Value}");

        Console.WriteLine("\nInactive Users Per Department by Severity:");
        foreach (var dept in GetInactiveUsersPerDepartmentBySeverity())
        {
            Console.WriteLine($"- {dept.Key}:");
            foreach (var sev in dept.Value)
                Console.WriteLine($"    {sev.Key}: {sev.Value}");
        }
    }

    public List<DeptAccessDebug> GetAccessDebugInfo()
    {
        load();

        var result = oge_data
            .Where(u => !string.IsNullOrWhiteSpace(u.AccessDisplayName))
            .GroupBy(u => string.IsNullOrWhiteSpace(u.Department) ? "Unknown" : u.Department)
            .Select(deptGroup =>
            {
                var users = deptGroup
                    .GroupBy(u => u.Uid)
                    .Select(userGroup =>
                    {
                        var accesses = userGroup
                            .Select(u => u.AccessSourceName?.Trim())
                            .Where(a => !string.IsNullOrWhiteSpace(a) && !IsEmployeeBaseAccess(a))
                            .Distinct()
                            .ToList();

                        bool hasElevated = userGroup
                        .Any(u => IsElevatedAccessName(u.AccessDisplayName)
                            && !u.IsManager.Equals("TRUE", StringComparison.OrdinalIgnoreCase));

                        return new UserAccessDebug
                        {
                            Uid = userGroup.Key,
                            Name = userGroup.First().DisplayName,
                            Accesses = accesses,
                            AccessCount = accesses.Count,
                            IsElevatedAccess = hasElevated
                        };
                    })
                    .ToList();

                return new DeptAccessDebug
                {
                    Department = deptGroup.Key,
                    AverageAccessCount = users.Any() ? users.Average(u => u.AccessCount) : 0,
                    Users = users.OrderByDescending(u => u.AccessCount).ToList()
                };
            })
            .ToList();

        return result;
    }

    public HashSet<string> GetElevatedAccessUsers()
    {
        load();

        return oge_data
            .Where(u => !string.IsNullOrWhiteSpace(u.AccessDisplayName)
                    && IsElevatedAccessName(u.AccessDisplayName)
                    && !u.IsManager.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
            .Select(u => u.Uid)
            .ToHashSet();
    }

    public int GetInactiveUsersCount()
    {
        load();

        var result = (from emp in oge_data
                      where (emp.cloudLifecycleState == "inactive"
                         || string.IsNullOrWhiteSpace(emp.cloudLifecycleState))
                        && !string.IsNullOrWhiteSpace(emp.AccessDisplayName)
                      select emp.Uid).Distinct().Count();

        return result;
    }

    public Dictionary<string, int> GetTopDepartmentsByInactiveUsers(int topN)
    {
        load();

        var result = oge_data
            .Where(u => (u.cloudLifecycleState == "inactive" || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                        && !string.IsNullOrWhiteSpace(u.AccessDisplayName))
            .GroupBy(u => string.IsNullOrWhiteSpace(u.Department) ? "Unknown" : u.Department)
            .Select(g => new
            {
                Dept = g.Key,
                InactiveUserCount = g.Select(u => u.Uid).Distinct().Count()
            })
            .OrderByDescending(x => x.InactiveUserCount)
            .Take(topN)
            .ToDictionary(x => x.Dept, x => x.InactiveUserCount);

        return result;
    }

    public Dictionary<string, int> GetTopDepartmentsByUniqueAccesses(int topN)
    {
        load();

        var result = oge_data
            .Where(u => !string.IsNullOrWhiteSpace(u.AccessDisplayName))
            .GroupBy(u => string.IsNullOrWhiteSpace(u.Department) ? "Unknown" : u.Department)
            .Select(g => new
            {
                Dept = g.Key,
                UniqueAccessCount = g.Select(u => u.AccessDisplayName.Trim())
                                     .Distinct()
                                     .Count()
            })
            .OrderByDescending(x => x.UniqueAccessCount)
            .Take(topN)
            .ToDictionary(x => x.Dept, x => x.UniqueAccessCount);

        return result;
    }

    public void PrintAllManagerInfo()
    {
        load();
        var allManagers = GetAllManagers();

        Console.WriteLine($"--- Total Unique Managers Found: {allManagers.Count} ---");
        foreach (var mgr in allManagers)
            Console.WriteLine($"- {mgr.Name} ({mgr.Email}) | Dept: {mgr.Department} | Title: {mgr.JobTitle}");
    }

    public List<(string Name, string Email, string Department, string JobTitle)> GetAllManagers()
    {
        load();

        var managers = from emp in oge_data
                       where emp.IsManager.Equals("TRUE")
                       group emp by emp.Uid into mgrGroup
                       let first = mgrGroup.First()
                       orderby first.DisplayName ascending
                       select new
                       {
                           Name = first.DisplayName,
                           Email = first.WorkEmail,
                           Department = string.IsNullOrWhiteSpace(first.Department) ? "N/A" : first.Department,
                           JobTitle = string.IsNullOrWhiteSpace(first.JobTitle) ? "N/A" : first.JobTitle
                       };

        return managers.Select(m => (m.Name, m.Email, m.Department, m.JobTitle)).ToList();
    }

    public HashSet<string> GetAttentionUsers()
    {
        load();

        var dangerous = GetDangerousInactiveUsers();

        return oge_data
            .Where(u =>
                (u.cloudLifecycleState == "inactive" || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                && !string.IsNullOrWhiteSpace(u.AccessDisplayName)
                && !dangerous.Contains(u.Uid))
            .Select(u => u.Uid)
            .ToHashSet();
    }

    public HashSet<string> GetSafeInactiveUsers()
    {
        load();

        var dangerous = GetDangerousInactiveUsers();
        var attention = GetAttentionUsers();

        return oge_data
            .Where(u =>
                (u.cloudLifecycleState == "inactive" || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                && !string.IsNullOrWhiteSpace(u.AccessDisplayName)
                && !dangerous.Contains(u.Uid)
                && !attention.Contains(u.Uid))
            .Select(u => u.Uid)
            .ToHashSet();
    }
public async Task LoadCsvAsync(Stream csvStream)
{
    lock (_lock)
    {
        oge_data.Clear();
    }

    using (StreamReader reader = new StreamReader(csvStream))

    // The 'using' statement ensures the reader is closed properly
    {
        // Read the header line asynchronously
        string? header = await reader.ReadLineAsync();

        string? line;
        // Use await in the loop condition
        while ((line = await reader.ReadLineAsync()) != null)
        {
            string[] parts = SplitCsvLine(line);

            if (parts.Length < 12) // Adjusted to 12 based on your ColumnData usage
            {
                Console.WriteLine("Skipping invalid line: " + line);
                continue;
            }

            ColumnData data_line = new ColumnData(
                displayName: parts[0],
                firstName: parts[1],
                lastName: parts[2],
                workEmail: parts[3],
                cloudLifecycleState: parts[4],
                identityId: parts[5],
                isManager: parts[6],
                department: parts[7],
                jobTitle: parts[8],
                uid: parts[9],
                accessType: parts[10],
                accessSourceName: parts[10]
            );

            // AccessDisplayName is parts[11] based on your previous code
            if (parts.Length > 11)
            {
                data_line.AccessDisplayName = parts[11];
            }

            lock (_lock)
            {
                oge_data.Add(data_line);
            }
        }
    }

    NotifyChange();
}

    public List<(string Name, List<string> Systems)> GetInactiveUsersAndSystems()
    {
        load();

        var grouped = from emp in oge_data
                      where (emp.cloudLifecycleState == "inactive"
                         || string.IsNullOrWhiteSpace(emp.cloudLifecycleState))
                        && !string.IsNullOrWhiteSpace(emp.AccessDisplayName)
                      group emp by emp.DisplayName into userGroup
                      orderby userGroup.Key ascending
                      select new
                      {
                          Name = userGroup.Key,
                          Systems = (from e in userGroup
                                     select e.AccessDisplayName.Trim())
                                     .Where(a => !string.IsNullOrWhiteSpace(a))
                                     .Distinct()
                                     .ToList()
                      };

        return grouped.Select(g => (g.Name, g.Systems)).ToList();
    }

    public HashSet<string> GetInactiveUsersWithAccess()
    {
        load();

        // Filters for users that are inactive/null status 
        // AND have a non-empty AccessDisplayName
        return oge_data
            .Where(u =>
                (string.Equals(u.cloudLifecycleState, "inactive", StringComparison.OrdinalIgnoreCase)
                 || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                && !string.IsNullOrWhiteSpace(u.AccessDisplayName))
            .Select(u => u.Uid)
            .ToHashSet();
    }

public int GetTotalEmployeeCount()
{
    load();

    // Create a snapshot to avoid "Collection was modified" errors
    var snapshot = oge_data.ToList();

    return snapshot
        .Where(x => !string.IsNullOrWhiteSpace(x.Uid))
        .Select(x => x.Uid)
        .Distinct()
        .Count();
}


    public Dictionary<string, int> GetInactiveUsersPerDepartment()
    {
        load();

        var grouped = from emp in oge_data
                      where (emp.cloudLifecycleState == "inactive"
                          || string.IsNullOrWhiteSpace(emp.cloudLifecycleState))
                        && !string.IsNullOrWhiteSpace(emp.AccessDisplayName)
                      group emp by emp.Department into deptGroup
                      orderby deptGroup.Key ascending
                      select new
                      {
                          Department = string.IsNullOrWhiteSpace(deptGroup.Key) ? "Unknown" : deptGroup.Key,
                          UserCount = (from e in deptGroup select e.Uid).Distinct().Count()
                      };

        return grouped.ToDictionary(g => g.Department, g => g.UserCount);
    }

    public List<SystemDetail> GetSystemDetails(string uid, string systemName)
{
    load();

    if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(systemName))
        return new List<SystemDetail>();

    var userStatus = oge_data
        .Where(e => string.Equals(e.Uid, uid, StringComparison.OrdinalIgnoreCase))
        .Select(e => e.cloudLifecycleState)
        .FirstOrDefault() ?? "unknown";

    return oge_data
        .Where(e => string.Equals(e.Uid, uid, StringComparison.OrdinalIgnoreCase)
                 && string.Equals(e.AccessDisplayName?.Trim(), systemName.Trim(), StringComparison.OrdinalIgnoreCase))
        .DistinctBy(e => e.AccessSourceName?.Trim())  // <-- add this
        .Select(e => new SystemDetail
        {
            SourceSystem = string.IsNullOrWhiteSpace(e.AccessSourceName) ? "N/A" : e.AccessSourceName,
            Access = string.IsNullOrWhiteSpace(e.AccessType) ? "N/A" : e.AccessType,
            Description = string.IsNullOrWhiteSpace(e.AccessDescription) ? "N/A" : e.AccessDescription,
            Flagged = string.Equals(userStatus, "inactive", StringComparison.OrdinalIgnoreCase) ? "Yes" : "No",
            FlagReason = string.Equals(userStatus, "inactive", StringComparison.OrdinalIgnoreCase) ? "User status is inactive" : "User is active"
        })
        .ToList();
}
    public HashSet<string> GetDangerousInactiveUsers()
    {
        load();

        return oge_data
            .Where(u =>
                (u.cloudLifecycleState == "inactive" || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                && !string.IsNullOrWhiteSpace(u.AccessDisplayName)
                && IsDangerousAccess(u.AccessDisplayName))
            .Select(u => u.Uid)
            .ToHashSet();
    }

    public Dictionary<string, Dictionary<string, int>> GetInactiveUsersPerDepartmentBySeverity()
    {
        load();
        if (oge_data == null) return null;

        var groupedDept = oge_data
            .Where(u => (u.cloudLifecycleState == "inactive" || string.IsNullOrWhiteSpace(u.cloudLifecycleState))
                        && !string.IsNullOrWhiteSpace(u.AccessDisplayName))
            .GroupBy(u => string.IsNullOrWhiteSpace(u.Department) ? "Unknown" : u.Department)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var users = g.GroupBy(u => u.DisplayName)
                                 .Select(ug => string.Join(",", ug.Select(u => u.AccessDisplayName).Where(x => !string.IsNullOrWhiteSpace(x))))
                                 .ToList();

                    return new Dictionary<string, int>
                    {
                        ["Danger"] = users.Count(s => s.Split(',').Length >= 4),
                        ["Attention"] = users.Count(s => s.Split(',').Length >= 1 && s.Split(',').Length <= 3),
                        ["Safe"] = users.Count(s => string.IsNullOrWhiteSpace(s))
                    };
                }
            );

        return groupedDept;
    }
}