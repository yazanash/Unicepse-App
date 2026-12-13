using Bogus;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Core.Models.Employee;
using Uniceps.Core.Models.Payment;
using Uniceps.Core.Models.Player;
using Uniceps.Core.Models.Sport;
using Uniceps.Core.Models.Subscription;
using Uniceps.Entityframework.DbContexts;

namespace Uniceps.Helpers
{
    public class UnicepsDemoSeeder
    {
        public static void SeedDemoData(UnicepsDbContextFactory factory)
        {
            try { 
            var context = factory.CreateDbContext();
            // منع التكرار إذا كانت القاعدة مليانة
            if (context.Set<Player>().Any()) return;

            var random = new Random();
            var now = DateTime.Now;

            // 1. توليد الرياضات (Sports)
            var sports = new List<Sport>
        {
            new Sport { Name = "كمال أجسام (Gym)", Price = 150000, DaysInWeek = 6, DaysCount = 30, IsActive = true, SyncId = Guid.NewGuid() },
            new Sport { Name = "لياقة بدنية (Fitness)", Price = 120000, DaysInWeek = 3, DaysCount = 30, IsActive = true, SyncId = Guid.NewGuid() },
            new Sport { Name = "كروس فت (Crossfit)", Price = 200000, DaysInWeek = 4, DaysCount = 30, IsActive = true, SyncId = Guid.NewGuid() },
            new Sport { Name = "سباحة (Swimming)", Price = 250000, DaysInWeek = 3, DaysCount = 30, IsActive = true, SyncId = Guid.NewGuid() }
        };
            context.Set<Sport>().AddRange(sports);
            context.SaveChanges();

            // 2. توليد المدربين والموظفين (Employees)
            var trainerFaker = new Faker<Employee>()
                .RuleFor(e => e.FullName, f => f.Name.FullName())
                .RuleFor(e => e.Phone, f => $"09{f.Random.Number(30000000, 99999999)}")
                .RuleFor(e => e.IsTrainer, true)
                .RuleFor(e => e.IsActive, true)
                .RuleFor(e => e.Position, "مدرب صالة")
                .RuleFor(e => e.SalaryValue, 300000)
                .RuleFor(e => e.SyncId, f => f.Random.Guid());

            var trainers = trainerFaker.Generate(4);
            context.Set<Employee>().AddRange(trainers);
            context.SaveChanges();

            // 3. توليد اللاعبين / المشتركين (Players)
            var arabicFirstNames = new[] { "أحمد", "محمد", "علي", "عمر", "خالد", "طارق", "يزن", "كريم", "سامر", "رامي", "فادي", "باسل", "سارة", "نور", "ريم", "لينا", "هبة" };
            var arabicLastNames = new[] { "الحسن", "العلي", "الخطيب", "منصور", "خوري", "حداد", "شاهين", "درويش", "سليمان", "إبراهيم", "المصري", "الزعبي" };

            var playerFaker = new Faker<Player>()
                .RuleFor(p => p.FullName, f => $"{f.PickRandom(arabicFirstNames)} {f.PickRandom(arabicLastNames)}")
                .RuleFor(p => p.Phone, f => $"09{f.Random.Number(30000000, 99999999)}")
                .RuleFor(p => p.GenderMale, f => f.Random.Bool(0.7f))
                .RuleFor(p => p.UID, f => f.Random.Number(1000, 9999).ToString())
                .RuleFor(p => p.SyncId, f => f.Random.Guid());

            var players = playerFaker.Generate(150);
            context.Set<Player>().AddRange(players);
            context.SaveChanges();

            // 4. توليد الاشتراكات (Subscriptions) بتوزيع زمني يخدم الـ Demo
            var subscriptions = new List<Subscription>();
            var payments = new List<PlayerPayment>();
            var dailyReports = new List<DailyPlayerReport>();

            foreach (var player in players)
            {
                var sport = sports[random.Next(sports.Count)];
                var trainer = trainers[random.Next(trainers.Count)];

                // توزيع تواريخ انتهاء الاشتراكات لتبدو واقعية للغاية:
                // - 15% اشتراكات تنتهي خلال الأيام القليلة القادمة (اليوم أو خلال يومين-3 أيام) -> ممتازة لإظهار التنبيهات!
                // - 75% اشتراكات سارية وفعالة وموزعة على الشهر الحالي.
                // - 10% اشتراكات قديمة منتهية منذ فترة.

                double categoryRoll = random.NextDouble();
                DateTime endDate;
                DateTime startDate;

                if (categoryRoll < 0.15)
                {
                    // تنتهي خلال اليومين القادمين (لتظهر بالتنبيهات فوراً)
                    endDate = now.AddDays(random.Next(-1, 3));
                    startDate = endDate.AddDays(-30);
                }
                else if (categoryRoll < 0.90)
                {
                    // سارية وممتازة
                    startDate = now.AddDays(-random.Next(2, 20));
                    endDate = startDate.AddDays(30);
                }
                else
                {
                    // منتهية من زمان
                    endDate = now.AddDays(-random.Next(5, 20));
                    startDate = endDate.AddDays(-30);
                }

                var sub = new Subscription
                {
                    PlayerId = player.Id,
                    PlayerSyncId = player.SyncId,
                    SportId = sport.Id,
                    SportSyncId = sport.SyncId,
                    TrainerId = trainer.Id,
                    TrainerSyncId = trainer.SyncId,
                    SportName = sport.Name,
                    TrainerName = trainer.FullName,
                    Price = sport.Price,
                    PriceAfterOffer = sport.Price,
                    MonthCount = 1,
                    DaysCount = 30,
                    RollDate = startDate,
                    EndDate = endDate,
                    IsStopped = false,
                    IsRenewed = false,
                    SyncId = Guid.NewGuid()
                };

                sub.Code = sub.GenerateSubscriptionCode();
                subscriptions.Add(sub);
            }

            context.Set<Subscription>().AddRange(subscriptions);
            context.SaveChanges();

            // 5. توليد المدفوعات المالية المرتبطة بالاشتراكات (PlayerPayments)
            foreach (var sub in subscriptions)
            {
                // 80% دافعين كامل المبلغ، 20% عليهم أقساط أو متبقي
                bool fullyPaid = random.NextDouble() > 0.2;
                double paidValue = fullyPaid ? sub.PriceAfterOffer : sub.PriceAfterOffer * 0.5;

                var payment = new PlayerPayment
                {
                    PlayerId = sub.PlayerId,
                    PlayerSyncId = sub.PlayerSyncId,
                    SubscriptionId = sub.Id,
                    SubscriptionSyncId = sub.SyncId,
                    PaymentValue = paidValue,
                    PayDate = sub.RollDate,
                    CoveredFrom = sub.RollDate,
                    CoveredTo = sub.EndDate,
                    Des = fullyPaid ? "دفعة كاملة اشتراك جديد" : "دفعة أولى من الاشتراك",
                    SyncId = Guid.NewGuid()
                };
                payments.Add(payment);
            }

            context.Set<PlayerPayment>().AddRange(payments);
            context.SaveChanges();

            // 6. توليد سجلات الحضور اليومية (DailyPlayerReports) لإشعال الداشبورد والرسوم البيانية
            foreach (var sub in subscriptions.Where(s => s.EndDate >= now))
            {
                // لكل مشترك نشط، نولد من 3 إلى 8 زيارات في آخر أسبوعين
                int visitsCount = random.Next(3, 9);
                for (int i = 0; i < visitsCount; i++)
                {
                    var visitDate = now.Date.AddDays(-random.Next(0, 14));
                    var loginHour = random.Next(14, 21); // أوقات الذروة عصراً ومساءً

                    dailyReports.Add(new DailyPlayerReport
                    {
                        Date = visitDate,
                        loginTime = visitDate.AddHours(loginHour).AddMinutes(random.Next(0, 59)),
                        logoutTime = visitDate.AddHours(loginHour + 1).AddMinutes(random.Next(0, 59)),
                        PlayerId = sub.PlayerId,
                        PlayerSyncId = sub.PlayerSyncId,
                        SubscriptionId = sub.Id,
                        SubscriptionSyncId = sub.SyncId,
                        Code = sub.Code ?? "1000",
                        PlayerName = sub.Player?.FullName ?? "مشترك",
                        SportName = sub.SportName ?? "عام",
                        KeyNumber = random.Next(1, 50),
                        IsTakenKey = true,
                        IsLogged = true
                    });
                }
            }

            context.Set<DailyPlayerReport>().AddRange(dailyReports);
            context.SaveChanges();
            }
            catch(Exception ex)
            {
                Debug.WriteLine(ex.Message);
                Debug.WriteLine(ex.InnerException?.Message);
            }
        }
    }
}
