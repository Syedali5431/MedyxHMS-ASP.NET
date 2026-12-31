using MedyxHMS.Services.Clinical;
using Microsoft.AspNetCore.Mvc;

// Purpose: The panel with the early warning score of a patient on a ward or in the emergency department.
namespace MedyxHMS.Components
{
    public class EarlyWarningViewComponent : ViewComponent
    {
        private readonly EarlyWarningService _warning;
        public EarlyWarningViewComponent(EarlyWarningService warning) => _warning = warning;

        public async Task<IViewComponentResult> InvokeAsync(int patientId)
        {
            var panel = await _warning.PanelAsync(patientId);
            return panel == null ? Content("") : View(panel);
        }
    }
}
