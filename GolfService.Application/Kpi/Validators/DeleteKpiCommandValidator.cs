using FluentValidation;
using GolfService.Application.Kpi.Commands;

namespace GolfService.Application.Kpi.Validators;

public class DeleteKpiCommandValidator : AbstractValidator<DeleteKpiCommand>
{
    public DeleteKpiCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("KPI ID must be greater than 0");
    }
}