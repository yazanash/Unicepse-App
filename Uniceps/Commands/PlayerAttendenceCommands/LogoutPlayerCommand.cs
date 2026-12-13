using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Uniceps.Commands;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Stores;

namespace Uniceps.Commands.PlayerAttendenceCommands
{
    public class LogoutPlayerCommand : AsyncCommandBase
    {
        private readonly PlayersAttendenceStore _playersAttendenceStore;

        public LogoutPlayerCommand(PlayersAttendenceStore playersAttendenceStore)
        {
            _playersAttendenceStore = playersAttendenceStore;
        }

        public override async Task ExecuteAsync(object? parameter)
        {
            try
            {
                AttendanceTarget? target = parameter switch
                {
                    AttendanceTarget t => t,
                    DailyPlayerReport r => AttendanceTarget.ByLog(r.Id),
                    int logId => AttendanceTarget.ByLog(logId),
                    _ => null
                };
                if (target == null) return;

                await _playersAttendenceStore.ToggleAsync(target.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
