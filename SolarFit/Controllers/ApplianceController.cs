using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.Services;
using SolarFit.ViewModels;

namespace SolarFit.Controllers
{
    // Add / Edit / Remove appliances inside an assessment. These actions are called with
    // JavaScript fetch (AJAX) from the Details page, so they return a table row (partial view)
    // or validation errors (JSON) instead of a whole page.
    [Authorize(Roles = AppRoles.Owner)]
    [Route("assessments/{assessmentId:int}/appliances")]
    public class ApplianceController : Controller
    {
        private const string RowView = "~/Views/Assessment/_ApplianceRow.cshtml";

        private readonly SolarFitContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AssessmentAccessService _access;

        public ApplianceController(
            SolarFitContext context,
            UserManager<ApplicationUser> userManager,
            AssessmentAccessService access)
        {
            _context = context;
            _userManager = userManager;
            _access = access;
        }

        // POST /assessments/5/appliances/add
        [HttpPost("add")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add([FromRoute] int assessmentId, [Bind(Prefix = "NewAppliance")] ApplianceFormViewModel model)
        {
            var assessment = await _access.FindOwnedAsync(assessmentId, _userManager.GetUserId(User)!);
            if (assessment == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return ValidationErrors();
            }

            var entry = new ApplianceEntry { AssessmentId = assessmentId };
            ApplyForm(entry, model);
            _context.ApplianceEntries.Add(entry);
            _access.RecordInputChange(assessment);
            await _context.SaveChangesAsync();

            return PartialView(RowView, ToRow(entry, canEdit: true));
        }

        // POST /assessments/5/appliances/edit/12
        [HttpPost("edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int assessmentId, [FromRoute] int id, [Bind(Prefix = "NewAppliance")] ApplianceFormViewModel model)
        {
            var assessment = await _access.FindOwnedAsync(assessmentId, _userManager.GetUserId(User)!);
            if (assessment == null)
            {
                return NotFound();
            }

            var entry = await _context.ApplianceEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.AssessmentId == assessmentId);
            if (entry == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return ValidationErrors();
            }

            ApplyForm(entry, model);
            _access.RecordInputChange(assessment);
            await _context.SaveChangesAsync();

            return PartialView(RowView, ToRow(entry, canEdit: true));
        }

        // POST /assessments/5/appliances/remove/12
        [HttpPost("remove/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove([FromRoute] int assessmentId, [FromRoute] int id)
        {
            var assessment = await _access.FindOwnedAsync(assessmentId, _userManager.GetUserId(User)!);
            if (assessment == null)
            {
                return NotFound();
            }

            var entry = await _context.ApplianceEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.AssessmentId == assessmentId);
            if (entry == null)
            {
                return NotFound();
            }

            _context.ApplianceEntries.Remove(entry);
            _access.RecordInputChange(assessment);
            await _context.SaveChangesAsync();

            return Ok();
        }

        // Shared with AssessmentController.Details, which renders the same rows.
        public static ApplianceRowViewModel ToRow(ApplianceEntry entry, bool canEdit)
        {
            return new ApplianceRowViewModel
            {
                Id = entry.Id,
                AssessmentId = entry.AssessmentId,
                Name = entry.Name,
                Watts = entry.Watts,
                Quantity = entry.Quantity,
                HoursPerDay = entry.HoursPerDay,
                UsagePeriod = entry.UsagePeriod,
                IsCritical = entry.IsCritical,
                IsMotorLoad = entry.IsMotorLoad,
                CanEdit = canEdit
            };
        }

        private static void ApplyForm(ApplianceEntry entry, ApplianceFormViewModel model)
        {
            entry.Name = model.Name.Trim();
            entry.Watts = model.Watts;
            entry.Quantity = model.Quantity;
            entry.HoursPerDay = model.HoursPerDay;
            entry.UsagePeriod = model.UsagePeriod;
            entry.IsCritical = model.IsCritical;
            entry.IsMotorLoad = model.IsMotorLoad;
        }

        // 400 Bad Request with { "NewAppliance.Watts": ["Watts must be greater than 0."], ... }
        // so the page can show each message under its field.
        private BadRequestObjectResult ValidationErrors()
        {
            var errors = ModelState
                .Where(e => e.Value != null && e.Value.Errors.Count > 0)
                .ToDictionary(
                    e => e.Key,
                    e => e.Value!.Errors.Select(x => x.ErrorMessage).ToArray());
            return BadRequest(errors);
        }
    }
}
