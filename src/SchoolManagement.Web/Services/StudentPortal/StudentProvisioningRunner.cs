namespace SchoolManagement.Web.Services.StudentPortal;

/// <summary>State of the background account-creation run (counts only; never a password).</summary>
public sealed record ProvisioningRun(string StartedByUserId, string StartedBy, DateTime StartedAt, bool Running, int Done, int Total,
    DateTime? FinishedAt = null, string? ExportId = null, int Issued = 0, int Failed = 0, string? Error = null, string? Verification = null);

/// <summary>
/// Runs "create all student accounts" in the background (about 420 password hashes take a while), one run at a time, with its
/// own service scope and the Super Admin who started it as the actor. The page polls <see cref="Current"/> for progress.
/// </summary>
public sealed class StudentProvisioningRunner(IServiceScopeFactory scopes, ILogger<StudentProvisioningRunner> logger)
{
    private readonly object _gate = new();
    private ProvisioningRun? _run;

    public ProvisioningRun? Current { get { lock (_gate) return _run; } }

    /// <summary>The last finished run's task, for tests to await.</summary>
    public Task? Completion { get; private set; }

    public bool TryStart(Actor actor)
    {
        lock (_gate)
        {
            if (_run is { Running: true }) return false;
            _run = new ProvisioningRun(actor.UserId, actor.Name, DateTime.UtcNow, true, 0, 0);
            Completion = Task.Run(() => RunAsync(actor));
            return true;
        }
    }

    private void Update(Func<ProvisioningRun, ProvisioningRun> change)
    {
        lock (_gate) _run = change(_run!);
    }

    private async Task RunAsync(Actor actor)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IStudentAccountService>();
            var result = await service.ProvisionAllAsync(actor, new SyncProgress(p => Update(r => r with { Done = p.Done, Total = p.Total })));
            Update(r => r with
            {
                Running = false, FinishedAt = DateTime.UtcNow, ExportId = result.ExportId, Issued = result.Issued, Failed = result.Failed,
                Error = result.Error, Verification = result.Verification,
            });
        }
        catch (Exception ex)
        {
            // The message only: nothing in it holds a password (they live in the workbook alone).
            logger.LogError("Student account creation stopped: {Error}", ex.GetType().Name + ": " + ex.Message);
            Update(r => r with { Running = false, FinishedAt = DateTime.UtcNow, Error = "The run stopped unexpectedly. Accounts created so far are kept, and their passwords are in the pending workbook under Exports." });
        }
    }

    /// <summary>Reports synchronously (Progress&lt;T&gt; would post to the thread pool and could report out of order).</summary>
    private sealed class SyncProgress(Action<(int Done, int Total)> report) : IProgress<(int Done, int Total)>
    {
        public void Report((int Done, int Total) value) => report(value);
    }
}
