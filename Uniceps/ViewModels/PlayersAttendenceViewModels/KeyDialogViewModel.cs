using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Uniceps.Commands;
using Uniceps.Core.Models.Player;
using Uniceps.navigation.Extensions;
using Uniceps.Stores;

namespace Uniceps.ViewModels.PlayersAttendenceViewModels
{
    public class KeyDialogViewModel : ViewModelBase , IQueryAttributable
    {
        public int LogId { get; set; }
        public string PlayerName { get; set; } = "";
        public int Key { get; set; }
        public ICommand AddKeyCommand { get; }
        private readonly PlayersAttendenceStore _playersAttendenceStore;
        public KeyDialogViewModel( PlayersAttendenceStore playersAttendenceStore)
        {
            _playersAttendenceStore = playersAttendenceStore;
            AddKeyCommand = new AddKeyCommand(_playersAttendenceStore, this);
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue<int>("LogId", out var logId))
            {
                LogId = logId;
            }
            if (query.TryGetValue<string>("PlayerName", out string? playerName))
            {
                PlayerName = playerName??"";
            }
        }
    }
}
