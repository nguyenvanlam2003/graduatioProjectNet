using FluentValidation;
using GolfService.Application.Kpi.Queries;

namespace GolfService.Application.Kpi.Validators;

public class KpiReportQueryValidator : AbstractValidator<KpiReportQuery>
{
    public KpiReportQueryValidator()
    {
        RuleFor(x => x.KpiReportRequestDto).NotNull().WithMessage("KPI report request is required");

        When(x => x.KpiReportRequestDto.StartDate.HasValue && x.KpiReportRequestDto.EndDate.HasValue, () => {
            RuleFor(x => x.KpiReportRequestDto.StartDate)
                .LessThanOrEqualTo(x => x.KpiReportRequestDto.EndDate).WithMessage("Start date must be before or equal to end date");

            RuleFor(x => x.KpiReportRequestDto.EndDate)
                .GreaterThanOrEqualTo(x => x.KpiReportRequestDto.StartDate).WithMessage("End date must be after or equal to start date");
        });

        // Validate branch IDs if provided
        When(x => x.KpiReportRequestDto.BranchIds != null && x.KpiReportRequestDto.BranchIds.Any(), () => {
            RuleFor(x => x.KpiReportRequestDto.BranchIds)
                .Must(list => list != null && list.All(id => id > 0))
                .WithMessage("All branch IDs must be greater than 0");
        });

        // Validate employee IDs if provided
        When(x => x.KpiReportRequestDto.EmployeeIds != null && x.KpiReportRequestDto.EmployeeIds.Any(), () => {
            RuleFor(x => x.KpiReportRequestDto.EmployeeIds)
                .Must(list => list != null && list.All(id => id > 0))
                .WithMessage("All employee IDs must be greater than 0");
        });

        // Validate employee name search if provided
        // When(x => !string.IsNullOrEmpty(x.KpiReportRequestDto.EmployeeNameSearch), () => {
        //     RuleFor(x => x.KpiReportRequestDto.EmployeeNameSearch)
        //         // .MaximumLength(100)
        //         // .WithMessage("Employee name search cannot exceed 100 characters");
        // });
    }
}