using FluentValidation;
using GolfService.Application.Kpi.Queries;

namespace GolfService.Application.Kpi.Validators;

public class KpiReportExportExcelQueryValidator : AbstractValidator<KpiReportExportExcelQuery>
{
    public KpiReportExportExcelQueryValidator()
    {
        RuleFor(x => x.KpiReportExportExcelRequestDto).NotNull().WithMessage("KPI export excel request is required");

        RuleFor(x => x.KpiReportExportExcelRequestDto.Topic)
            .NotEmpty().WithMessage("Topic is required");

        When(x => x.KpiReportExportExcelRequestDto.StartDate.HasValue && x.KpiReportExportExcelRequestDto.EndDate.HasValue, () => {
            RuleFor(x => x.KpiReportExportExcelRequestDto.StartDate)
                .LessThanOrEqualTo(x => x.KpiReportExportExcelRequestDto.EndDate).WithMessage("Start date must be before or equal to end date");

            RuleFor(x => x.KpiReportExportExcelRequestDto.EndDate)
                .GreaterThanOrEqualTo(x => x.KpiReportExportExcelRequestDto.StartDate).WithMessage("End date must be after or equal to start date");
        });

        When(x => x.KpiReportExportExcelRequestDto.BranchIds != null && x.KpiReportExportExcelRequestDto.BranchIds.Any(), () => {
            RuleFor(x => x.KpiReportExportExcelRequestDto.BranchIds)
                .Must(list => list != null && list.All(id => id > 0))
                .WithMessage("All branch IDs must be greater than 0");
        });

        When(x => x.KpiReportExportExcelRequestDto.EmployeeIds != null && x.KpiReportExportExcelRequestDto.EmployeeIds.Any(), () => {
            RuleFor(x => x.KpiReportExportExcelRequestDto.EmployeeIds)
                .Must(list => list != null && list.All(id => id > 0))
                .WithMessage("All employee IDs must be greater than 0");
        });
    }
}