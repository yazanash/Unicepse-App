using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Uniceps.Core.Models.TrainingProgram;

namespace Uniceps.ViewModels.RoutineTemplateViewModels.RoutineDataViewModels
{
    public class MuscleGroupV2ListItemViewModel : ViewModelBase
    {
        public MuscleGroupV2 MuscleGroupV2;

        public MuscleGroupV2ListItemViewModel(MuscleGroupV2 muscleGroupV2)
        {
            MuscleGroupV2 = muscleGroupV2;
        }
        public List<MuscleHead> Heads => MuscleGroupV2.Heads.ToList();
        public string Code => MuscleGroupV2.Code;
        public string Name => MuscleGroupV2.Name;
        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
        }
    }
    public class MuscleHeadSelectItemViewModel : ViewModelBase
    {
        public MuscleHead MuscleHead { get; }
        public MuscleGroupV2 ParentMuscleGroup { get; }

        public MuscleHeadSelectItemViewModel(MuscleHead muscleHead, MuscleGroupV2 parentMuscleGroup)
        {
            MuscleHead = muscleHead;
            ParentMuscleGroup = parentMuscleGroup;
        }

        public string Code => MuscleHead.Code; 
        public string Name => MuscleHead.Name;
        public string MuscleGroupName => ParentMuscleGroup?.Name ?? string.Empty;

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
                // يمكنك هنا إطلاق حدث أو استدعاء دالة لتحديث الفلترة فوراً
            }
        }
    }
}
