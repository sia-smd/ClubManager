using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Helper;

public static class UnitIdHelper
{
    public static async Task<int> AllocateNextIdAsync(PoolManagerContext db) =>
        (await db.Units.MaxAsync(u => (int?)u.Id) ?? 0) + 1;
}
