using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Uniceps.Core.Models.DailyActivity;
using Uniceps.Stores;
using Uniceps.ViewModels.PlayersAttendenceViewModels;
using Uniceps.Views.PlayersAttendenceViews;

namespace Uniceps.Commands
{
    public class AddKeyCommand : AsyncCommandBase
    {
        private readonly PlayersAttendenceStore _playersAttendenceStore;
        private readonly KeyDialogViewModel _keyDialogViewModel;
        public AddKeyCommand(PlayersAttendenceStore playersAttendenceStore, KeyDialogViewModel keyDialogViewModel)
        {
            _playersAttendenceStore = playersAttendenceStore;
            _keyDialogViewModel = keyDialogViewModel;
        }

        public async override Task ExecuteAsync(object? parameter)
        {
            try
            {
                AttendanceTarget? target = parameter switch
                {
                    AttendanceTarget t => t,
                    int logId => AttendanceTarget.ByLog(logId),
                    _ => null
                };
                if (target == null) return;

                if (_keyDialogViewModel.Key > 0)
                    await _playersAttendenceStore.AssignKeyAsync(target.Value, _keyDialogViewModel.Key);
                else
                    await _playersAttendenceStore.CancelKeyAsync(target.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
