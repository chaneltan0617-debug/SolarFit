using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarFit.Data;
using SolarFit.Models;
using SolarFit.Services;
using SolarFit.ViewModels;

namespace SolarFit.Controllers;

[Authorize(Roles = $"{AppRoles.Owner},{AppRoles.Installer}")]
[Route("assessments/{assessmentId:int}/quotations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class QuotationController(
    SolarFitContext context,
    UserManager<ApplicationUser> userManager,
    AssessmentAccessService access,
    ILogger<QuotationController> logger) : Controller
{
    [HttpGet("")]
    public Task<IActionResult> Index(int assessmentId) => ShowAsync(assessmentId, new QuotationInput());

    [HttpPost("")]
    [Authorize(Roles = AppRoles.Installer)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([FromRoute] int assessmentId, [Bind(Prefix = "Quote")] QuotationInput input)
    {
        var installerId = userManager.GetUserId(User)!;
        if (input.TotalPrice is decimal price && decimal.Round(price, 2) != price)
            ModelState.AddModelError("Quote.TotalPrice", "Enter a price with up to two decimal places.");

        if (input.ValidUntil is DateTime validUntil && validUntil.Date < DateTime.Today)
            ModelState.AddModelError("Quote.ValidUntil", "Choose today or a future date.");

        if (input.ArrayKwp is double array && !double.IsFinite(array))
            ModelState.AddModelError("Quote.ArrayKwp", "Enter a finite array size.");
        if (input.BatteryKwh is double battery && !double.IsFinite(battery))
            ModelState.AddModelError("Quote.BatteryKwh", "Enter a finite battery capacity.");
        if (input.InverterKw is double inverter && !double.IsFinite(inverter))
            ModelState.AddModelError("Quote.InverterKw", "Enter a finite inverter rating.");

        if (!ModelState.IsValid)
            return await ShowAsync(assessmentId, input, requireShare: true);

        // Keep the share check and insert in one transaction so an unshare cannot slip between them.
        try
        {
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (!await access.ListFor(installerId, isInstaller: true).AnyAsync(a => a.Id == assessmentId))
                return NotFound();

            context.Quotations.Add(new Quotation
            {
                AssessmentId = assessmentId,
                InstallerId = installerId,
                ConfigurationType = input.Configuration!.Value,
                ArrayKwp = input.ArrayKwp!.Value,
                BatteryKwh = input.BatteryKwh,
                InverterKw = input.InverterKw!.Value,
                TotalPrice = input.TotalPrice!.Value,
                ValidUntil = input.ValidUntil?.Date,
                Notes = input.Notes?.Trim(),
                CreatedAt = DateTime.Now
            });
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception exception) when (exception is DbUpdateException or System.Data.Common.DbException)
        {
            logger.LogError(exception, "Could not save a quotation for assessment {AssessmentId}.", assessmentId);
            ModelState.AddModelError(string.Empty, "SolarFit couldn't save your quotation. Check the list before submitting again.");
            return await ShowAsync(assessmentId, input, requireShare: true);
        }

        TempData["QuotationMessage"] = "Quotation submitted to the assessment owner.";
        return RedirectToAction(nameof(Index), new { assessmentId });
    }

    private async Task<IActionResult> ShowAsync(int assessmentId, QuotationInput input, bool requireShare = false)
    {
        var userId = userManager.GetUserId(User)!;
        var assessment = await access.ViewableBy(userId, User.IsInRole(AppRoles.Installer))
            .Where(a => a.Id == assessmentId)
            .Select(a => new { a.Name, a.UserId, IsShared = a.Shares.Any(s => s.InstallerId == userId) })
            .SingleOrDefaultAsync();
        if (assessment == null || (requireShare && !assessment.IsShared))
            return NotFound();

        var isOwner = assessment.UserId == userId && User.IsInRole(AppRoles.Owner);
        var quotations = await context.Quotations.AsNoTracking().Include(q => q.Installer)
            .Where(q => q.AssessmentId == assessmentId && (isOwner || q.InstallerId == userId))
            .OrderByDescending(q => q.CreatedAt).ThenByDescending(q => q.Id).ToListAsync();

        return View("Index", new QuotationPageViewModel
        {
            AssessmentId = assessmentId,
            AssessmentName = assessment.Name,
            CanSubmit = assessment.IsShared && User.IsInRole(AppRoles.Installer),
            Quote = input,
            Quotations = quotations
        });
    }
}
