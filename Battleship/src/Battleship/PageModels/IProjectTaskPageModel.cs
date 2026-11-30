using Battleship.Models;
using CommunityToolkit.Mvvm.Input;

namespace Battleship.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}