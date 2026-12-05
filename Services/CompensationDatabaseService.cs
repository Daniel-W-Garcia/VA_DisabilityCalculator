using SQLite;
using VACalculatorApp.Models;

namespace VACalculatorApp.Services;

public class CompensationDatabaseService
{
    private SQLiteAsyncConnection _database;
    private readonly string _dbPath;

    public CompensationDatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "compensation_rates.db3");
    }

    private Task? _initTask;

    private Task Init()
    {
        // A failed attempt is not kept, so the next lookup tries again instead of failing until the app restarts.
        if (_initTask is null || _initTask.IsFaulted)
        {
            _initTask = InitCore();
        }

        return _initTask;
    }

    private async Task InitCore()
    {
        // The bundled database is read-only reference data. Refresh it on every launch
        // so an app update that ships new rates replaces the copy from the old version.
        await CopyDatabaseFromBundle();

        _database = new SQLiteAsyncConnection(_dbPath);
    }

    private async Task CopyDatabaseFromBundle()
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync("compensation_rates.db3");
        using var fileStream = new FileStream(_dbPath, FileMode.Create, FileAccess.Write);
        await stream.CopyToAsync(fileStream);
    }

    public async Task<float> GetRate(int disabilityPercentage, bool isMarried, int parents, int children)
    {
        await Init();

        // Normalize inputs
        parents = Math.Clamp(parents, 0, 2);
        children = children > 0 ? 1 : 0;

        var rate = await _database.Table<CompensationRate>()
            .Where(r => r.DisabilityPercentage == disabilityPercentage
                        && r.IsMarried == isMarried
                        && r.Parents == parents
                        && r.Children == children)
            .FirstOrDefaultAsync();

        return rate?.Rate ?? -1;
    }

    public async Task<float> GetAdditionalRate(int disabilityPercentage, string rateType)
    {
        await Init();

        var rate = await _database.Table<AdditionalRate>()
            .Where(r => r.DisabilityPercentage == disabilityPercentage
                        && r.RateType == rateType)
            .FirstOrDefaultAsync();

        return rate?.Rate ?? 0;
    }
}