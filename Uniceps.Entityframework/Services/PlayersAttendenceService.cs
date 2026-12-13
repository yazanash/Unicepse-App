using Microsoft.EntityFrameworkCore;
using Uniceps.Core.Exceptions;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Core.Models.Player;
using Uniceps.Core.Models.Subscription;
using Uniceps.Entityframework.DbContexts;

namespace Uniceps.Entityframework.Services
{
    public class PlayersAttendenceService
    {
        private readonly UnicepsDbContextFactory _contextFactory;
        private static readonly SemaphoreSlim _gate = new(1, 1);

        public PlayersAttendenceService(UnicepsDbContextFactory contextFactory)
        {
            _contextFactory = contextFactory;
        }
        public async Task<AttendanceResult> ToggleAsync(AttendanceTarget target)
        {
            await _gate.WaitAsync();
            try
            {
                using UnicepsDbContext context = _contextFactory.CreateDbContext();
                var now = DateTime.Now;

                DailyPlayerReport? open = await OpenSessions(context, target).FirstOrDefaultAsync();
                if (open != null)
                {
                    open.Close(now);
                    context.Set<DailyPlayerReport>().Update(open);
                    await context.SaveChangesAsync();
                    return new(AttendanceAction.LoggedOut, open);
                }

                Subscription sub = await FindActiveSubscription(context, target, now);
                var report = DailyPlayerReport.Open(sub, now);
                context.Set<DailyPlayerReport>().Add(report);
                await context.SaveChangesAsync();
                return new(AttendanceAction.LoggedIn, report);
            }
            finally { _gate.Release(); }
        }

        private static IQueryable<DailyPlayerReport> OpenSessions(UnicepsDbContext c, AttendanceTarget t)
        {
            var today = DateTime.Today;
            var q = c.Set<DailyPlayerReport>().Where(x => x.IsLogged && x.Date >= today && x.Date < today.AddDays(1));

            if (t.SubscriptionId is int s) return q.Where(x => x.SubscriptionId == s);
            if (t.PlayerId is int p) return q.Where(x => x.PlayerId == p);      
            if (!string.IsNullOrEmpty(t.Code)) return q.Where(x => x.Code == t.Code);
            if (t.LogId is int l) return q.Where(x => x.Id == l);

            throw new ArgumentException("لازم تحدد كود أو لاعب أو اشتراك");
        }

        private static async Task<Subscription> FindActiveSubscription(UnicepsDbContext c, AttendanceTarget t, DateTime now)
        {
            var q = c.Set<Subscription>().Include(x => x.Player).Where(x => x.EndDate >= now);

            if (t.SubscriptionId is int s) q = q.Where(x => x.Id == s);
            else if (!string.IsNullOrEmpty(t.Code)) q = q.Where(x => x.Code == t.Code);
            else if (t.PlayerId is int p) q = q.Where(x => x.PlayerId == p);
            else if(t.LogId != null) throw new Exception("هذا السجل غير مفتوح");
            Subscription? sub = await q.OrderByDescending(x => x.EndDate).FirstOrDefaultAsync();  
            if (sub != null) return sub;

            if (t.PlayerId is int pid)
            {
                Player? player = await c.Set<Player>().FirstOrDefaultAsync(x => x.Id == pid);
                throw new Exception(player == null ? "هذا اللاعب غير موجود" : $" اللاعب {player.FullName} منتهي الاشتراك");
            }
            throw new Exception("هذا الكود غير فعال او الاشتراك منتهي");
        }

        public Task<DailyPlayerReport> AssignKeyAsync(AttendanceTarget target, int keyNumber) =>
     MutateOpenAsync(target, async (c, log) =>
     {
         bool taken = await c.Set<DailyPlayerReport>().AnyAsync(x =>
             x.Id != log.Id && x.IsLogged && x.IsTakenKey &&
             x.KeyNumber == keyNumber && x.Date >= DateTime.Today);
         if (taken)
             throw new PlayerConflictException("هذا المفتاح مع لاعب اخر لم يخرج بعد");
         log.AssignKey(keyNumber);
     });

        public Task<DailyPlayerReport> ReturnKeyAsync(AttendanceTarget target) =>
            MutateOpenAsync(target, (_, log) => { log.ReturnKey(); return Task.CompletedTask; });

        public Task<DailyPlayerReport> CancelKeyAsync(AttendanceTarget target) =>
            MutateOpenAsync(target, (_, log) => { log.CancelKey(); return Task.CompletedTask; });

        private async Task<DailyPlayerReport> MutateOpenAsync(
    AttendanceTarget target, Func<UnicepsDbContext, DailyPlayerReport, Task> change)
        {
            await _gate.WaitAsync();
            try
            {
                using UnicepsDbContext context = _contextFactory.CreateDbContext();
                DailyPlayerReport log = await OpenSessions(context, target).FirstOrDefaultAsync()
                    ?? throw new NotExistException("اللاعب غير مسجل دخول اليوم");
                await change(context, log);
                await context.SaveChangesAsync();
                return log;
            }
            finally { _gate.Release(); }
        }
        public async Task<DailyPlayerReport?> GetOpenSessionAsync(AttendanceTarget target)
        {
            using UnicepsDbContext context = _contextFactory.CreateDbContext();
            return await OpenSessions(context, target).AsNoTracking().FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<DailyPlayerReport>> GetDayAsync(DateTime day)
        {
            using UnicepsDbContext context = _contextFactory.CreateDbContext();
            var start = day.Date; var end = start.AddDays(1);
            return await context.Set<DailyPlayerReport>().AsNoTracking()
                .Where(x => x.Date >= start && x.Date < end)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<DailyPlayerReport>> GetPlayerHistoryAsync(int playerId)
        {
            using UnicepsDbContext context = _contextFactory.CreateDbContext();
            return await context.Set<DailyPlayerReport>().AsNoTracking()
                .Where(x => x.PlayerId == playerId)
                .ToListAsync();
        }
    }
}
