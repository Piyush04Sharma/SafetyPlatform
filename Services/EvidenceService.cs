using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Services;

public interface IEvidenceService
{
    Task<(int Saved, List<string> Errors)> SaveAsync(IEnumerable<IFormFile>? files, int incidentId, int? investigationId, string uploadedBy);
    string GetPath(Evidence e);
    void Delete(Evidence e);
}

/// <summary>Stores uploaded evidence outside wwwroot (App_Data/uploads) so files are only served to logged-in users.</summary>
public class EvidenceService : IEvidenceService
{
    private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".pdf" };
    private const long MaxBytes = 5 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly string _folder;

    public EvidenceService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _folder = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(_folder);
    }

    public async Task<(int Saved, List<string> Errors)> SaveAsync(IEnumerable<IFormFile>? files, int incidentId, int? investigationId, string uploadedBy)
    {
        var errors = new List<string>();
        var saved = 0;
        if (files == null) return (0, errors);

        foreach (var f in files)
        {
            if (f.Length == 0) continue;
            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!Allowed.Contains(ext)) { errors.Add($"{f.FileName}: only JPG, PNG and PDF files are allowed."); continue; }
            if (f.Length > MaxBytes) { errors.Add($"{f.FileName}: file is larger than 5 MB."); continue; }

            var stored = Guid.NewGuid().ToString("N") + ext;
            await using (var fs = File.Create(Path.Combine(_folder, stored)))
                await f.CopyToAsync(fs);

            _db.Evidences.Add(new Evidence
            {
                IncidentId = incidentId,
                InvestigationId = investigationId,
                FileName = Path.GetFileName(f.FileName),
                StoredFileName = stored,
                UploadedBy = uploadedBy
            });
            saved++;
        }
        if (saved > 0) await _db.SaveChangesAsync();
        return (saved, errors);
    }

    public string GetPath(Evidence e) => Path.Combine(_folder, e.StoredFileName);

    public void Delete(Evidence e)
    {
        var path = GetPath(e);
        if (File.Exists(path)) File.Delete(path);
    }
}
