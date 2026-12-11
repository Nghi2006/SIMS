using System.Collections;
using System.Reflection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Persistence.CsvStorage;

public class CsvUnitOfWork : IUnitOfWork
{
    private readonly string _dataDirectory;
    private readonly Dictionary<Type, IList> _tables = new();
    private readonly HashSet<Type> _dirtyTypes = new();
    private readonly Dictionary<Type, object> _repositories = new();

    // Map CSV file names to their corresponding entities
    private static readonly Dictionary<Type, string> FileNames = new()
    {
        [typeof(AppUser)] = "users.csv",
        [typeof(IdentityRole)] = "roles.csv",
        [typeof(IdentityUserRole<string>)] = "user_roles.csv",
        [typeof(Department)] = "departments.csv",
        [typeof(Student)] = "students.csv",
        [typeof(Faculty)] = "faculties.csv",
        [typeof(Course)] = "courses.csv",
        [typeof(Semester)] = "semesters.csv",
        [typeof(Enrollment)] = "enrollments.csv",
        [typeof(AcademicRecord)] = "academic_records.csv",
        [typeof(AuditLog)] = "audit_logs.csv"
    };

    public CsvUnitOfWork(IOptions<CsvStorageOptions> options)
    {
        _dataDirectory = options.Value.DataDirectory;
        Directory.CreateDirectory(_dataDirectory);
    }

    public string GetFilePath<T>() => GetFilePath(typeof(T));

    public string GetFilePath(Type type)
    {
        var fileName = FileNames.TryGetValue(type, out var mapped)
            ? mapped
            : $"{type.Name.ToLowerInvariant()}s.csv";
        return Path.Combine(_dataDirectory, fileName);
    }

    public IGenericRepository<T> Repository<T>() where T : class
    {
        var type = typeof(T);
        if (!_repositories.TryGetValue(type, out var repo))
        {
            var repoType = typeof(CsvGenericRepository<>).MakeGenericType(type);
            repo = Activator.CreateInstance(repoType, this)!;
            _repositories[type] = repo;
        }
        return (IGenericRepository<T>)repo;
    }

    // Load table data from CSV into the current session cache
    public async Task<List<T>> GetTableAsync<T>() where T : class, new()
    {
        var type = typeof(T);
        if (!_tables.TryGetValue(type, out var existing))
        {
            var loaded = await CsvFileHelper.ReadAllAsync<T>(GetFilePath(type));
            _tables[type] = loaded;
            return loaded;
        }
        return (List<T>)existing;
    }

    internal List<T>? GetCachedTable<T>() where T : class
    {
        return _tables.TryGetValue(typeof(T), out var existing) ? (List<T>)existing : null;
    }

    // Find an entity by primary key to automatically populate navigation properties
    internal async Task<object?> FindEntityByKeyAsync(Type entityType, object key)
    {
        var method = typeof(CsvUnitOfWork)
            .GetMethod(nameof(GetTableAsync), BindingFlags.Public | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);

        var task = (Task)method.Invoke(this, null)!;
        await task.ConfigureAwait(false);

        var resultProp = task.GetType().GetProperty("Result")!;
        var list = (IEnumerable)resultProp.GetValue(task)!;
        var idProp = entityType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
        if (idProp == null) return null;

        foreach (var item in list)
        {
            var itemId = idProp.GetValue(item);
            if (itemId != null && itemId.Equals(key))
            {
                // Skip if the related record has been soft-deleted
                if (item is BaseEntity baseEntity && baseEntity.IsDeleted)
                    return null;
                return item;
            }
        }
        return null;
    }

    public void MarkDirty<T>() => _dirtyTypes.Add(typeof(T));

    public void MarkDirty(Type type) => _dirtyTypes.Add(type);

    // Save all modified tables to their respective CSV files
    public async Task<int> CompleteAsync()
    {
        int savedTables = 0;

        foreach (var type in _dirtyTypes.ToList())
        {
            if (!_tables.TryGetValue(type, out var list)) continue;

            var writeMethod = typeof(CsvFileHelper)
                .GetMethod(nameof(CsvFileHelper.WriteAllAsync), BindingFlags.Public | BindingFlags.Static)!
                .MakeGenericMethod(type);

            var task = (Task)writeMethod.Invoke(null, new object[] { GetFilePath(type), list })!;
            await task.ConfigureAwait(false);
            savedTables++;
        }

        _dirtyTypes.Clear();
        return savedTables;
    }

    public void Dispose()
    {
        _tables.Clear();
        _dirtyTypes.Clear();
        _repositories.Clear();
    }
}