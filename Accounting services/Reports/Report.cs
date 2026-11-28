using Serilog;

namespace ItServiceAccounting.Reports;

public abstract class Report(ILogger logger)
{
    protected void Generate(string path, object parameters, Action<string> build)
    {
        var name = GetType().Name;
        logger.Information("Generating {Report} to {Path} with {@Parameters}", name, path, parameters);
        string? temporary = null;
        try
        {
            var target = Path.GetFullPath(path);
            temporary = Path.Combine(Path.GetDirectoryName(target)!, $".report-{Guid.NewGuid():N}{Path.GetExtension(target)}");
            build(temporary);
            File.Move(temporary, target, overwrite: true);
            logger.Information("Generated {Report} at {Path}", name, target);
        }
        catch (Exception ex)
        {
            logger.Error(ex, "Failed to generate {Report} at {Path}", name, path);
            throw;
        }
        finally
        {
            if (temporary != null && File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
