using FluentValidation;
using GolfService.Application.Kpi.Queries;

namespace GolfService.Application.Kpi.Validators;

public class GetKpisQueryValidator : AbstractValidator<GetKpisQuery>
{
    public GetKpisQueryValidator()
    {
        RuleFor(x => x.GetKpisRequestDto).NotNull().WithMessage("request is required");
        RuleFor(x => x.GetKpisRequestDto.Page).GreaterThan(0).WithMessage("page must be greater than 0");
        // RuleFor(x => x.GetKpisRequestDto.PageSize).InclusiveBetween(1, 100).WithMessage("page size must be between 1 and 100");

        // Validate EmployeeType if provided
        When(x => !string.IsNullOrEmpty(x.GetKpisRequestDto.EmployeeType), () => {
            RuleFor(x => x.GetKpisRequestDto.EmployeeType)
                .Must(BeValidEmployeeType)
                .WithMessage("employee_type must be one of: 'pt', 'sale', 'all'");
        });

        When(x => x.GetKpisRequestDto.StartDate.HasValue && x.GetKpisRequestDto.EndDate.HasValue, () => {
            RuleFor(x => x.GetKpisRequestDto)
                .Must(x => x.StartDate <= x.EndDate)
                .WithMessage("start date must be before end date");
        });
    }

    private bool BeValidEmployeeType(string? employeeType)
    {
        if (string.IsNullOrEmpty(employeeType))
            return true; // null or empty is allowed

        var validTypes = new[] { "pt", "sale", "all" };
        return validTypes.Contains(employeeType.ToLower());
    }
}