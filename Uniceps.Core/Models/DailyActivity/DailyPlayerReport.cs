using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Uniceps.Core.Common;

namespace Uniceps.Core.Models.DailyActivity
{
    public enum AttendanceAction { LoggedIn, LoggedOut }

    public sealed record AttendanceResult(AttendanceAction Action, DailyPlayerReport Report);

    public readonly record struct AttendanceTarget(string? Code = null, int? PlayerId = null, int? SubscriptionId = null, int? LogId = null)
    {
        public static AttendanceTarget ByCode(string code) => new(Code: code);
        public static AttendanceTarget ByPlayer(int playerId) => new(PlayerId: playerId);
        public static AttendanceTarget BySubscription(int subscriptionId) => new(SubscriptionId: subscriptionId);
        public static AttendanceTarget ByLog(int logId) => new(LogId: logId);
    }
    public class DailyPlayerReport : DomainObject
    {
        public DateTime Date { get; set; }
        public DateTime loginTime { get; set; }
        public DateTime logoutTime { get; set; }
        public int PlayerId { get; set; }
        public Guid PlayerSyncId { get; set; }
        public int SubscriptionId { get; set; }
        public Guid SubscriptionSyncId { get; set; }
        public string Code { get; set; } = "";
        public string PlayerName { get; set; } = "";
        public string SportName { get; set; } = "";
        public int KeyNumber { get; set; }
        public bool IsTakenKey { get; set; }
        public bool IsLogged { get; set; }
        public DataStatus DataStatus { get; set; }

        public void MergeWith(DailyPlayerReport dailyPlayerReport)
        {
            Date = dailyPlayerReport.Date;
            loginTime = dailyPlayerReport.loginTime;
            logoutTime = dailyPlayerReport.logoutTime;
            PlayerId = dailyPlayerReport.PlayerId;
            PlayerSyncId = dailyPlayerReport.PlayerSyncId;
            SubscriptionId = dailyPlayerReport.SubscriptionId;
            SubscriptionSyncId = dailyPlayerReport.SubscriptionSyncId;
            Code = dailyPlayerReport.Code;
            PlayerName = dailyPlayerReport.PlayerName;
            SportName = dailyPlayerReport.SportName;
            KeyNumber = dailyPlayerReport.KeyNumber;
            IsTakenKey = dailyPlayerReport.IsTakenKey;
            IsLogged = dailyPlayerReport.IsLogged;
        }
        public static DailyPlayerReport Open(Subscription.Subscription sub, DateTime now) => new()
        {
            Date = now,
            loginTime = now,
            logoutTime = now,
            IsLogged = true,
            PlayerId = sub.PlayerId,
            PlayerSyncId = sub.PlayerSyncId,
            SubscriptionId = sub.Id,
            SubscriptionSyncId = sub.SyncId,
            PlayerName = sub.Player?.FullName ?? "",
            SportName = sub.SportName ?? "",
            Code = sub.Code ?? "",
            DataStatus = DataStatus.ToCreate,
        };

        public void Close(DateTime now)
        {
            IsLogged = false;
            logoutTime = now;
            Touch();
        }

        public void AssignKey(int number)
        {
            if (number <= 0) throw new ArgumentOutOfRangeException(nameof(number));
            KeyNumber = number;
            IsTakenKey = true;
            Touch();
        }

        public void ReturnKey()   
        {
            IsTakenKey = false;
            Touch();
        }

        public void CancelKey() 
        {
            KeyNumber = 0;
            IsTakenKey = false;
            Touch();
        }

        private void Touch()
        {
            if (DataStatus != DataStatus.ToCreate)
                DataStatus = DataStatus.ToUpdate;
        }
    }
}
