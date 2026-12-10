using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;

namespace SolarFit.Services
{
    // Reads SystemParameter values from the database at the moment they are needed, so an
    // administrator's change applies to the next computation without redeploying.
    public class ParameterService
    {
        private readonly SolarFitContext _context;

        public ParameterService(SolarFitContext context)
        {
            _context = context;
        }

        public async Task<decimal> GetValueAsync(string key)
        {
            var parameter = await _context.SystemParameters
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Key == key);

            if (parameter == null)
            {
                throw new InvalidOperationException(
                    $"System parameter '{key}' is missing. An administrator must add it before this can be used.");
            }

            return parameter.Value;
        }

        // Turns the owner's brownout answer into hours of backup for essential appliances.
        // "Rarely" (or no grid connection) means no backup is needed.
        public async Task<double> GetBackupHoursAsync(BrownoutFrequency? frequency)
        {
            var key = BackupHoursKey(frequency);
            return key == null ? 0 : (double)await GetValueAsync(key);
        }

        public static string? BackupHoursKey(BrownoutFrequency? frequency)
        {
            return frequency switch
            {
                BrownoutFrequency.Sometimes => ParameterKeys.BackupHoursSometimes,
                BrownoutFrequency.Often => ParameterKeys.BackupHoursOften,
                _ => null
            };
        }
    }
}
